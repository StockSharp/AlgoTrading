import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class dskyz_dafe_genesis_strategy(Strategy):
    """Dskyz DAFE GENESIS trading rules."""

    def __init__(self):
        super(dskyz_dafe_genesis_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastSmaLength"] = self.Param("FastSmaLength", 9).SetDisplay("FastSmaLength", "FastSmaLength calculation length.", "Parameters")
        self._settings["SlowSmaLength"] = self.Param("SlowSmaLength", 30).SetDisplay("SlowSmaLength", "SlowSmaLength calculation length.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 9).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._settings["LongRsi"] = self.Param("LongRsi", Decimal.Parse("55", CultureInfo.InvariantCulture)).SetDisplay("LongRsi", "LongRsi threshold.", "Parameters")
        self._settings["ShortRsi"] = self.Param("ShortRsi", Decimal.Parse("45", CultureInfo.InvariantCulture)).SetDisplay("ShortRsi", "ShortRsi threshold.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 8).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 21).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._price_area = None
        self._indicators = {}
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastSmaLength(self):
        return self._settings["FastSmaLength"].Value

    @FastSmaLength.setter
    def FastSmaLength(self, value):
        self._settings["FastSmaLength"].Value = value

    @property
    def SlowSmaLength(self):
        return self._settings["SlowSmaLength"].Value

    @SlowSmaLength.setter
    def SlowSmaLength(self, value):
        self._settings["SlowSmaLength"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def LongRsi(self):
        return self._settings["LongRsi"].Value

    @LongRsi.setter
    def LongRsi(self, value):
        self._settings["LongRsi"].Value = value

    @property
    def ShortRsi(self):
        return self._settings["ShortRsi"].Value

    @ShortRsi.setter
    def ShortRsi(self, value):
        self._settings["ShortRsi"].Value = value

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def SlowEmaLength(self):
        return self._settings["SlowEmaLength"].Value

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._settings["SlowEmaLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dskyz_dafe_genesis_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._price_area = None
        self._indicators = {}
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastSmaLength, self.SlowSmaLength, self.FastEmaLength, self.SlowEmaLength, self.RsiLength) < 1 or self.LongRsi > 100 or self.ShortRsi < 0 or self.ShortRsi >= self.LongRsi:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dskyz_dafe_genesis_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self._price_area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime)
        fast_ma = self._mean("fastSma", self.FastSmaLength, candle.ClosePrice); slow_ma = self._mean("slowSma", self.SlowSmaLength, candle.ClosePrice); rsi = self._rsi("rsi", self.RsiLength, candle.ClosePrice, candle.OpenTime)
        if any(v is None for v in (fast, slow, fast_ma, slow_ma, rsi)) or not self._can_trade(): return
        if self.Position > 0 and fast < slow or self.Position < 0 and fast > slow: self._move_to(Decimal(0))
        elif self.Position == 0 and fast_ma > slow_ma and rsi > self.LongRsi and fast > slow: self._move_to(self.Volume)
        elif self.Position == 0 and fast_ma < slow_ma and rsi < self.ShortRsi and fast < slow: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed and not result.IsEmpty else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("fast", "slow"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def CreateClone(self):
        return dskyz_dafe_genesis_strategy()
