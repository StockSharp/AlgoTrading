import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Math, Convert, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_band_touch_smi_macd_angle_strategy(Strategy):
    """Long-only band touches filtered by true double-smoothed SMI and MACD-histogram slopes in degrees."""

    def __init__(self):
        super(bollinger_band_touch_smi_macd_angle_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Population close band length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Positive population-deviation band multiplier.", "Parameters")
        self._settings["SmiLength"] = self.Param("SmiLength", 14).SetDisplay("SmiLength", "High-low range for the stochastic momentum index.", "Parameters")
        self._settings["SmiSignalLength"] = self.Param("SmiSignalLength", 3).SetDisplay("SmiSignalLength", "Each of the two EMA smoothing stages for SMI distance and range.", "Parameters")
        self._settings["MacdFast"] = self.Param("MacdFast", 12).SetDisplay("MacdFast", "Fast close EMA period of MACD.", "Parameters")
        self._settings["MacdSlow"] = self.Param("MacdSlow", 26).SetDisplay("MacdSlow", "Slow close EMA period of MACD.", "Parameters")
        self._settings["MacdSignal"] = self.Param("MacdSignal", 9).SetDisplay("MacdSignal", "EMA signal period; its difference from MACD forms the histogram.", "Parameters")
        self._settings["SmiAngleThreshold"] = self.Param("SmiAngleThreshold", Decimal.Parse("60", CultureInfo.InvariantCulture)).SetDisplay("SmiAngleThreshold", "Exclusive positive upper bound on the SMI one-bar slope angle in degrees.", "Parameters")
        self._settings["MacdAngleThreshold"] = self.Param("MacdAngleThreshold", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("MacdAngleThreshold", "Exclusive positive upper bound on the MACD-histogram one-bar slope angle in degrees.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = None
        self._smi_distance_first = self._smi_distance_second = self._smi_range_first = self._smi_range_second = self._fast = self._slow = self._signal = None
        self._prices = []
        self._previous_smi = self._previous_histogram = None

    @property
    def BollingerLength(self):
        return self._settings["BollingerLength"].Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._settings["BollingerLength"].Value = value

    @property
    def BollingerMultiplier(self):
        return self._settings["BollingerMultiplier"].Value

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._settings["BollingerMultiplier"].Value = value

    @property
    def SmiLength(self):
        return self._settings["SmiLength"].Value

    @SmiLength.setter
    def SmiLength(self, value):
        self._settings["SmiLength"].Value = value

    @property
    def SmiSignalLength(self):
        return self._settings["SmiSignalLength"].Value

    @SmiSignalLength.setter
    def SmiSignalLength(self, value):
        self._settings["SmiSignalLength"].Value = value

    @property
    def MacdFast(self):
        return self._settings["MacdFast"].Value

    @MacdFast.setter
    def MacdFast(self, value):
        self._settings["MacdFast"].Value = value

    @property
    def MacdSlow(self):
        return self._settings["MacdSlow"].Value

    @MacdSlow.setter
    def MacdSlow(self, value):
        self._settings["MacdSlow"].Value = value

    @property
    def MacdSignal(self):
        return self._settings["MacdSignal"].Value

    @MacdSignal.setter
    def MacdSignal(self, value):
        self._settings["MacdSignal"].Value = value

    @property
    def SmiAngleThreshold(self):
        return self._settings["SmiAngleThreshold"].Value

    @SmiAngleThreshold.setter
    def SmiAngleThreshold(self, value):
        self._settings["SmiAngleThreshold"].Value = value

    @property
    def MacdAngleThreshold(self):
        return self._settings["MacdAngleThreshold"].Value

    @MacdAngleThreshold.setter
    def MacdAngleThreshold(self, value):
        self._settings["MacdAngleThreshold"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bollinger_band_touch_smi_macd_angle_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = None
        self._smi_distance_first = self._smi_distance_second = self._smi_range_first = self._smi_range_second = self._fast = self._slow = self._signal = None
        self._prices = []
        self._previous_smi = self._previous_histogram = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0 or self.SmiLength < 2 or self.SmiSignalLength < 1 or self.MacdFast < 1 or self.MacdSlow <= self.MacdFast or self.MacdSignal < 1 or not 0 < self.SmiAngleThreshold <= 90 or not 0 < self.MacdAngleThreshold <= 90:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        self._smi_distance_first = ExponentialMovingAverage()
        self._smi_distance_first.Length = self.SmiSignalLength
        self._smi_distance_second = ExponentialMovingAverage()
        self._smi_distance_second.Length = self.SmiSignalLength
        self._smi_range_first = ExponentialMovingAverage()
        self._smi_range_first.Length = self.SmiSignalLength
        self._smi_range_second = ExponentialMovingAverage()
        self._smi_range_second.Length = self.SmiSignalLength
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.MacdFast
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.MacdSlow
        self._signal = ExponentialMovingAverage()
        self._signal.Length = self.MacdSignal
        super(bollinger_band_touch_smi_macd_angle_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        center = self._read(self._average, candle.ClosePrice, candle.OpenTime)
        spread = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        fast = self._read(self._fast, candle.ClosePrice, candle.OpenTime)
        slow = self._read(self._slow, candle.ClosePrice, candle.OpenTime)
        histogram = None
        if fast is not None and slow is not None:
            macd = fast - slow
            signal = self._read(self._signal, macd, candle.OpenTime)
            if signal is not None:
                histogram = macd - signal
        self._prices.append((candle.HighPrice, candle.LowPrice))
        if len(self._prices) > self.SmiLength:
            self._prices.pop(0)
        smi = None
        if len(self._prices) == self.SmiLength:
            high = max(v[0] for v in self._prices)
            low = min(v[1] for v in self._prices)
            distance = self._read(self._smi_distance_first, candle.ClosePrice - (high + low) / Decimal(2), candle.OpenTime)
            span = self._read(self._smi_range_first, high - low, candle.OpenTime)
            double_distance = self._read(self._smi_distance_second, distance, candle.OpenTime) if distance is not None else None
            double_range = self._read(self._smi_range_second, span, candle.OpenTime) if span is not None else None
            if double_distance is not None and double_range is not None:
                smi = Decimal(200) * double_distance / double_range if double_range > 0 else Decimal.Zero
        previous_smi = self._previous_smi
        previous_histogram = self._previous_histogram
        self._previous_smi, self._previous_histogram = smi, histogram
        if center is None or spread is None or not self._can_trade():
            return
        if self.Position > 0:
            if candle.ClosePrice >= center + self.BollingerMultiplier * spread:
                self._move_to(Decimal.Zero)
            return
        if self.Position != 0 or candle.ClosePrice > center - self.BollingerMultiplier * spread or smi is None or previous_smi is None or histogram is None or previous_histogram is None:
            return
        smi_angle = Math.Atan(float(smi - previous_smi)) * 180.0 / Math.PI
        macd_angle = Math.Atan(float(histogram - previous_histogram)) * 180.0 / Math.PI
        if 0 < smi_angle < float(self.SmiAngleThreshold) and 0 < macd_angle < float(self.MacdAngleThreshold):
            self._move_to(self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bollinger_band_touch_smi_macd_angle_strategy()
