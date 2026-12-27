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


class beta_weighted_ma_strategy(Strategy):
    def __init__(self):
        super(beta_weighted_ma_strategy, self).__init__()
        self._pLength = self.Param("Length", 50).SetDisplay("Length", "Length", "Strategy")
        self._pAlpha = self.Param("Alpha", 3.0).SetDisplay("Alpha", "Alpha", "Strategy")
        self._pBeta = self.Param("Beta", 3.0).SetDisplay("Beta", "Beta", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def Length(self):
        return int(self._pLength.Value)

    @Length.setter
    def Length(self, value):
        self._pLength.Value = value

    @property
    def Alpha(self):
        return float(self._pAlpha.Value)

    @Alpha.setter
    def Alpha(self, value):
        self._pAlpha.Value = value

    @property
    def Beta(self):
        return float(self._pBeta.Value)

    @Beta.setter
    def Beta(self, value):
        self._pBeta.Value = value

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
        self._prices = []
        self._previous_price = None
        self._previous_average = None

    def OnReseted(self):
        super(beta_weighted_ma_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(beta_weighted_ma_strategy, self).OnStarted2(time)
        self._reset_state()
        import math
        if self.Length < 2 or self.Alpha <= 0 or self.Beta <= 0:
            raise InvalidOperationException("A length of at least two and positive beta shape parameters are required.")
        logs = [(self.Alpha - 1.0) * math.log((j + 0.5) / self.Length) + (self.Beta - 1.0) * math.log(1.0 - (j + 0.5) / self.Length) for j in range(self.Length)]
        largest = max(logs)
        self._weights = [math.exp(value - largest) for value in logs]
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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
        self._prices.append(float(candle.ClosePrice))
        if len(self._prices) > self.Length:
            self._prices.pop(0)
        if len(self._prices) < self.Length:
            return
        average = sum(price * weight for price, weight in zip(reversed(self._prices), self._weights)) / sum(self._weights)
        previous_price, previous_average = self._previous_price, self._previous_average
        self._previous_price, self._previous_average = float(candle.ClosePrice), average
        if previous_price is None:
            return
        is_buy = previous_price <= previous_average and float(candle.ClosePrice) > average
        is_sell = previous_price >= previous_average and float(candle.ClosePrice) < average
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
        if self.Position > 0 and (False or expired or is_sell):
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
        return beta_weighted_ma_strategy()
