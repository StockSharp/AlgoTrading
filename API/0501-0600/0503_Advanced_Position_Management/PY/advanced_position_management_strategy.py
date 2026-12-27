import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class advanced_position_management_strategy(Strategy):
    def __init__(self):
        super(advanced_position_management_strategy, self).__init__()
        self._pFastLength = self.Param("FastLength", 10).SetDisplay("Fast Length", "Fast Length", "Strategy")
        self._pSlowLength = self.Param("SlowLength", 20).SetDisplay("Slow Length", "Slow Length", "Strategy")
        self._pTakeProfitPercent = self.Param("TakeProfitPercent", 3.0).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pTakeProfit2Percent = self.Param("TakeProfit2Percent", 6.0).SetDisplay("Take Profit2Percent", "Take Profit2Percent", "Strategy")
        self._pTakeProfit3Percent = self.Param("TakeProfit3Percent", 9.0).SetDisplay("Take Profit3Percent", "Take Profit3Percent", "Strategy")
        self._pFirstExitFraction = self.Param[Decimal]("FirstExitFraction", Decimal.Parse("0.3333333333333333333333333333", __import__('System').Globalization.CultureInfo.InvariantCulture)).SetDisplay("First Exit Fraction", "First Exit Fraction", "Strategy")
        self._pSecondExitFraction = self.Param[Decimal]("SecondExitFraction", Decimal.Parse("0.3333333333333333333333333333", __import__('System').Globalization.CultureInfo.InvariantCulture)).SetDisplay("Second Exit Fraction", "Second Exit Fraction", "Strategy")
        self._pTrailingPercent = self.Param("TrailingPercent", 0.0).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self.OrderRegistering += self._begin_order
        self.OrderReceived += self._resume_order
        self.OwnTradeReceived += self._count_fill
        self._reset_state()

    @property
    def FastLength(self):
        return int(self._pFastLength.Value)

    @FastLength.setter
    def FastLength(self, value):
        self._pFastLength.Value = value

    @property
    def SlowLength(self):
        return int(self._pSlowLength.Value)

    @SlowLength.setter
    def SlowLength(self, value):
        self._pSlowLength.Value = value

    @property
    def TakeProfitPercent(self):
        return float(self._pTakeProfitPercent.Value)

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._pTakeProfitPercent.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def TakeProfit2Percent(self):
        return float(self._pTakeProfit2Percent.Value)

    @TakeProfit2Percent.setter
    def TakeProfit2Percent(self, value):
        self._pTakeProfit2Percent.Value = value

    @property
    def TakeProfit3Percent(self):
        return float(self._pTakeProfit3Percent.Value)

    @TakeProfit3Percent.setter
    def TakeProfit3Percent(self, value):
        self._pTakeProfit3Percent.Value = value

    @property
    def FirstExitFraction(self):
        return float(self._pFirstExitFraction.Value)

    @FirstExitFraction.setter
    def FirstExitFraction(self, value):
        self._pFirstExitFraction.Value = value

    @property
    def SecondExitFraction(self):
        return float(self._pSecondExitFraction.Value)

    @SecondExitFraction.setter
    def SecondExitFraction(self, value):
        self._pSecondExitFraction.Value = value

    @property
    def TrailingPercent(self):
        return float(self._pTrailingPercent.Value)

    @TrailingPercent.setter
    def TrailingPercent(self, value):
        self._pTrailingPercent.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._recorded_fills = {}
        self._previous_difference = self._target = None
        self._initial_quantity = Decimal.Zero
        self._peak = 0.0
        self._stage = self._cooldown = 0

    def OnReseted(self):
        super(advanced_position_management_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(advanced_position_management_strategy, self).OnStarted2(time)
        self._reset_state()
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowLength
        if self.StopLossPercent <= 0 or not 0 < self.TakeProfitPercent < self.TakeProfit2Percent < self.TakeProfit3Percent or min(self.FirstExitFraction, self.SecondExitFraction, self.TrailingPercent, self.CooldownBars) < 0 or self.FirstExitFraction + self.SecondExitFraction >= 1:
            raise InvalidOperationException("Invalid quantity, profit ladder, stop, exit fractions, trailing distance or cooldown.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _record_fill(self, subscription, fill):
        change = fill.Trade.TradeVolume if fill.Order.Side == Sides.Buy else Decimal.Negate(fill.Trade.TradeVolume)
        before = float(self._fill_position)
        signed = float(change)
        if before == 0 or before * signed > 0:
            self._entry_price = (self._entry_price * abs(before) + float(fill.Trade.TradePrice) * abs(signed)) / (abs(before) + abs(signed))
        elif abs(signed) > abs(before):
            self._entry_price = float(fill.Trade.TradePrice)
        self._fill_position = Decimal.Add(self._fill_position, change)
        if self._fill_position == 0:
            self._entry_price = 0.0

    def _record_pending(self, order):
        self._pending_order = order

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        if not self._fast.IsFormed or not self._slow.IsFormed:
            return
        previous = self._previous_difference
        self._previous_difference = fast - slow
        # Keep the current receipt until synchronous registration callbacks have unwound.
        retired = [order for order, quantity in self._recorded_fills.items()
                   if order != self._pending_order and order.State in (OrderStates.Done, OrderStates.Failed)
                   and quantity >= Decimal.Subtract(order.Volume, order.Balance)]
        for order in retired:
            self._recorded_fills.pop(order, None)
        if self._cooldown > 0:
            self._cooldown -= 1
        if self._target is not None:
            self._reconcile_target()
            return
        if not self._can_trade:
            return
        if self.Position == 0:
            if self._cooldown > 0 or previous is None:
                return
            side = 1 if previous <= 0 and fast > slow else -1 if previous >= 0 and fast < slow else 0
            if not side:
                return
            self._stage = 0
            self._initial_quantity = self.Volume
            self._peak = float(candle.ClosePrice)
            self._target = self.Volume if side > 0 else Decimal.Negate(self.Volume)
            self._reconcile_target()
            return
        sign = 1 if self.Position > 0 else -1
        price = float(candle.ClosePrice)
        self._peak = max(self._peak, price) if sign > 0 else min(self._peak, price)
        profit = sign * (price / self._entry_price - 1.0) * 100.0
        trailing = self.TrailingPercent > 0 and (price <= self._peak * (1.0 - self.TrailingPercent / 100.0) if sign > 0 else price >= self._peak * (1.0 + self.TrailingPercent / 100.0))
        if profit <= -self.StopLossPercent or trailing or profit >= self.TakeProfit3Percent:
            self._target = Decimal.Zero
            self._cooldown = self.CooldownBars
            self._reconcile_target()
            return
        stage = 2 if profit >= self.TakeProfit2Percent else 1 if profit >= self.TakeProfitPercent else 0
        if stage <= self._stage:
            return
        self._stage = stage
        step = self.Security.VolumeStep if self.Security.VolumeStep is not None else Decimal.One
        first = Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Multiply(self._initial_quantity, self._pFirstExitFraction.Value), step)), step)
        second = Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Multiply(self._initial_quantity, self._pSecondExitFraction.Value), step)), step)
        remaining = Decimal.Subtract(self._initial_quantity, first)
        if stage >= 2:
            remaining = Decimal.Subtract(remaining, second)
        self._target = remaining if sign > 0 else Decimal.Negate(remaining)
        self._reconcile_target()

    def _begin_order(self, order):
        self._recorded_fills[order] = Decimal.Zero

    def _resume_order(self, subscription, order):
        self._reconcile_target()

    def _count_fill(self, subscription, fill):
        quantity = self._recorded_fills.get(fill.Order, Decimal.Zero)
        self._recorded_fills[fill.Order] = Decimal.Add(quantity, fill.Trade.TradeVolume)
        self._reconcile_target()

    def _reconcile_target(self):
        if self._target is None or not self._can_trade:
            return
        if self._pending_order is not None:
            recorded = self._recorded_fills.get(self._pending_order, Decimal.Zero)
            if recorded < Decimal.Subtract(self._pending_order.Volume, self._pending_order.Balance):
                return
        delta = Decimal.Subtract(self._target, self.Position)
        if delta == 0:
            self._target = None
            return
        step = self.Security.VolumeStep if self.Security.VolumeStep is not None else Decimal.One
        quantity = Decimal.Abs(delta)
        if self.Security.MaxVolume is not None and quantity > self.Security.MaxVolume:
            quantity = self.Security.MaxVolume
        quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(quantity, step)), step)
        minimum = self.Security.MinVolume if self.Security.MinVolume is not None else step
        if quantity < minimum:
            raise InvalidOperationException("The remaining target cannot be represented by a native order quantity.")
        self._pending_order = self.BuyMarket(quantity) if delta > 0 else self.SellMarket(quantity)

    def CreateClone(self):
        return advanced_position_management_strategy()
