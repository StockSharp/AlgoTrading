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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ema_crossover_filters_strategy(Strategy):
    """Ema Crossover Filters trading rules."""

    def __init__(self):
        super(ema_crossover_filters_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 9).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["FilterEmaLength"] = self.Param("FilterEmaLength", 50).SetDisplay("FilterEmaLength", "FilterEmaLength calculation length.", "Parameters")
        self._settings["MediumEmaLength"] = self.Param("MediumEmaLength", 100).SetDisplay("MediumEmaLength", "MediumEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 200).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_entry = self._previous_exit = None
        self._price_area = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def FilterEmaLength(self):
        return self._settings["FilterEmaLength"].Value

    @FilterEmaLength.setter
    def FilterEmaLength(self, value):
        self._settings["FilterEmaLength"].Value = value

    @property
    def MediumEmaLength(self):
        return self._settings["MediumEmaLength"].Value

    @MediumEmaLength.setter
    def MediumEmaLength(self, value):
        self._settings["MediumEmaLength"].Value = value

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
        super(ema_crossover_filters_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_entry = self._previous_exit = None
        self._price_area = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.FilterEmaLength, self.MediumEmaLength, self.SlowEmaLength) < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_crossover_filters_strategy, self).OnStarted2(time)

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
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); filt = self._ema("filter", self.FilterEmaLength, candle.ClosePrice, candle.OpenTime)
        medium = self._ema("medium", self.MediumEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime)
        if any(v is None for v in (fast, filt, medium, slow)): return
        entry = medium - slow; exit_value = medium - filt; before_entry = self._previous_entry; before_exit = self._previous_exit; self._previous_entry = entry; self._previous_exit = exit_value
        if not self._can_trade() or before_entry is None: return
        if self.Position > 0 and before_exit >= 0 and exit_value < 0 or self.Position < 0 and before_exit <= 0 and exit_value > 0: self._move_to(Decimal(0))
        elif before_entry <= 0 and entry > 0 and fast > filt and self.Position <= 0: self._move_to(self.Volume)
        elif before_entry >= 0 and entry < 0 and fast < filt and self.Position >= 0: self._move_to(-self.Volume)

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
            if self._price_area is not None and key in ("fast", "filter", "medium", "slow"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def CreateClone(self):
        return ema_crossover_filters_strategy()
