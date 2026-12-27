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

class bollinger_ema_stats_strategy(Strategy):
    """Mean reversion using distinct population entry and frozen stop bands with a moving EMA exit."""

    def __init__(self):
        super(bollinger_ema_stats_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Population close band length.", "Parameters")
        self._settings["EntryMultiplier"] = self.Param("EntryMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("EntryMultiplier", "Positive entry-band deviation multiplier.", "Parameters")
        self._settings["StopMultiplier"] = self.Param("StopMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("StopMultiplier", "Wider deviation multiplier for a stop frozen at the entry signal.", "Parameters")
        self._settings["EmaPeriod"] = self.Param("EmaPeriod", 20).SetDisplay("EmaPeriod", "Close EMA period for the moving profit exit.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = self._ema = None
        self._stop_price = Decimal.Zero

    @property
    def BollingerLength(self):
        return self._settings["BollingerLength"].Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._settings["BollingerLength"].Value = value

    @property
    def EntryMultiplier(self):
        return self._settings["EntryMultiplier"].Value

    @EntryMultiplier.setter
    def EntryMultiplier(self, value):
        self._settings["EntryMultiplier"].Value = value

    @property
    def StopMultiplier(self):
        return self._settings["StopMultiplier"].Value

    @StopMultiplier.setter
    def StopMultiplier(self, value):
        self._settings["StopMultiplier"].Value = value

    @property
    def EmaPeriod(self):
        return self._settings["EmaPeriod"].Value

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._settings["EmaPeriod"].Value = value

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
        super(bollinger_ema_stats_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = self._ema = None
        self._stop_price = Decimal.Zero

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.EntryMultiplier <= 0 or self.StopMultiplier <= self.EntryMultiplier or self.EmaPeriod < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        super(bollinger_ema_stats_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)
            self._plot(area, self._ema)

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
        target = self._read(self._ema, candle.ClosePrice, candle.OpenTime)
        if center is None or spread is None or target is None or not self._can_trade():
            return
        if self.Position != 0:
            stopped = candle.LowPrice <= self._stop_price if self.Position > 0 else candle.HighPrice >= self._stop_price
            profitable = candle.ClosePrice >= target if self.Position > 0 else candle.ClosePrice <= target
            if stopped or profitable:
                self._move_to(Decimal.Zero)
            return
        if spread <= 0:
            return
        if candle.ClosePrice < center - self.EntryMultiplier * spread:
            stop = center - self.StopMultiplier * spread
            if candle.ClosePrice <= stop:
                return
            self._stop_price = stop
            self._move_to(self.Volume)
        elif candle.ClosePrice > center + self.EntryMultiplier * spread:
            stop = center + self.StopMultiplier * spread
            if candle.ClosePrice >= stop:
                return
            self._stop_price = stop
            self._move_to(-self.Volume)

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
        return bollinger_ema_stats_strategy()
