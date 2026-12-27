import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class triple_supertrend_strategy(Strategy):
    def __init__(self):
        super(triple_supertrend_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pAtrPeriod1 = self.Param("AtrPeriod1", 11).SetDisplay("Atr Period1", "Atr Period1", "Strategy")
        self._pFactor1 = self.Param("Factor1", 1.0).SetDisplay("Factor1", "Factor1", "Strategy")
        self._pAtrPeriod2 = self.Param("AtrPeriod2", 12).SetDisplay("Atr Period2", "Atr Period2", "Strategy")
        self._pFactor2 = self.Param("Factor2", 2.0).SetDisplay("Factor2", "Factor2", "Strategy")
        self._pAtrPeriod3 = self.Param("AtrPeriod3", 13).SetDisplay("Atr Period3", "Atr Period3", "Strategy")
        self._pFactor3 = self.Param("Factor3", 3.0).SetDisplay("Factor3", "Factor3", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def AtrPeriod1(self):
        return int(self._pAtrPeriod1.Value)

    @AtrPeriod1.setter
    def AtrPeriod1(self, value):
        self._pAtrPeriod1.Value = value

    @property
    def Factor1(self):
        return float(self._pFactor1.Value)

    @Factor1.setter
    def Factor1(self, value):
        self._pFactor1.Value = value

    @property
    def AtrPeriod2(self):
        return int(self._pAtrPeriod2.Value)

    @AtrPeriod2.setter
    def AtrPeriod2(self, value):
        self._pAtrPeriod2.Value = value

    @property
    def Factor2(self):
        return float(self._pFactor2.Value)

    @Factor2.setter
    def Factor2(self, value):
        self._pFactor2.Value = value

    @property
    def AtrPeriod3(self):
        return int(self._pAtrPeriod3.Value)

    @AtrPeriod3.setter
    def AtrPeriod3(self, value):
        self._pAtrPeriod3.Value = value

    @property
    def Factor3(self):
        return float(self._pFactor3.Value)

    @Factor3.setter
    def Factor3(self, value):
        self._pFactor3.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._bar_index = -1
        self._entry_index = -1
        self._peak = 0.0
        self._previous_up = None

    def OnReseted(self):
        super(triple_supertrend_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(triple_supertrend_strategy, self).OnStarted2(time)
        self._reset_state()
        self._first = SuperTrend()
        self._first.Length = self.AtrPeriod1
        self._first.Multiplier = Decimal(self.Factor1)
        self._second = SuperTrend()
        self._second.Length = self.AtrPeriod2
        self._second.Multiplier = Decimal(self.Factor2)
        self._third = SuperTrend()
        self._third.Length = self.AtrPeriod3
        self._third.Multiplier = Decimal(self.Factor3)
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._first)
            self._plot(area, self._second)
            self._plot(area, self._third)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _record_pending(self, order):
        self._pending_order = order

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
        self._bar_index += 1
        first = process_candle(self._first, candle)
        second = self._candle_value(self._second, candle)
        third = self._candle_value(self._third, candle)
        previous = self._previous_up
        self._previous_up = first.IsUpTrend if self._first.IsFormed else None
        if previous is None or not self._second.IsFormed or not self._third.IsFormed:
            return
        line = float(to_decimal(first))
        is_buy = not previous and first.IsUpTrend and float(candle.ClosePrice) > line and float(candle.ClosePrice) > second and float(candle.ClosePrice) > third
        is_sell = False
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        expired = False
        target = None
        if self.Position > 0 and (float(candle.ClosePrice) < line and float(candle.ClosePrice) < second and float(candle.ClosePrice) < third or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (False or expired or is_buy):
            target = Decimal.Zero
        if can_enter:
            if is_buy and self.Position <= 0:
                target = self.Volume
            elif is_sell and self.Position >= 0:
                target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._entry_index = self._bar_index
                self._peak = price

            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return triple_supertrend_strategy()
