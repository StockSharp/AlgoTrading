import clr

clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, ValueTuple, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Level1Fields
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Algo.Indicators import SuperTrend
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class supertrend_reversal_strategy(Strategy):
    def __init__(self):
        super(supertrend_reversal_strategy, self).__init__()
        self._pPeriod = self.Param("Period", 10).SetDisplay("Period", "Period", "Strategy")
        self._pMultiplier = self.Param("Multiplier", 3.0).SetDisplay("Multiplier", "Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 500).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._reset_state()

    @property
    def Period(self):
        return self._pPeriod.Value

    @Period.setter
    def Period(self, value):
        self._pPeriod.Value = value

    @property
    def Multiplier(self):
        return float(self._pMultiplier.Value)

    @Multiplier.setter
    def Multiplier(self, value):
        self._pMultiplier.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def CooldownBars(self):
        return self._pCooldownBars.Value

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._previous_trend = None
        self._cooldown = 0

    def OnReseted(self):
        super(supertrend_reversal_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(supertrend_reversal_strategy, self).OnStarted2(time)
        self._reset_state()
        self._trend = SuperTrend()
        self._trend.Length = self.Period
        self._trend.Multiplier = Decimal(self.Multiplier)
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._trend)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _apply_target(self, target):
        if not isinstance(target, Decimal):
            target = Decimal(target)
        delta = Decimal.Subtract(target, self.Position)
        if delta > 0:
            self._pending_order = self.BuyMarket(delta)
        elif delta < 0:
            self._pending_order = self.SellMarket(Decimal.Negate(delta))

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        trend = process_candle(self._trend, candle)
        if not self._trend.IsFormed or trend.IsEmpty:
            return
        previous = self._previous_trend
        self._previous_trend = trend.IsUpTrend
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade or previous is None or previous == trend.IsUpTrend:
            return
        target = self.Volume if trend.IsUpTrend else Decimal.Negate(self.Volume)
        if cooling:
            if self.Position == 0 or (self.Position > 0) == (target > 0):
                return
            target = Decimal.Zero
        if target == self.Position:
            return
        self._apply_target(target)
        self._cooldown = self.CooldownBars

    def CreateClone(self):
        return supertrend_reversal_strategy()
