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


class bitcoin_exponential_profit_strategy(Strategy):
    def __init__(self):
        super(bitcoin_exponential_profit_strategy, self).__init__()
        self._pFastLength = self.Param("FastLength", 9).SetDisplay("Fast Length", "Fast Length", "Strategy")
        self._pSlowLength = self.Param("SlowLength", 21).SetDisplay("Slow Length", "Slow Length", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pRiskPercent = self.Param("RiskPercent", 1.0).SetDisplay("Risk Percent", "Risk Percent", "Strategy")
        self._pRewardMultiplier = self.Param("RewardMultiplier", 2.0).SetDisplay("Reward Multiplier", "Reward Multiplier", "Strategy")
        self._pTrailingPercent = self.Param("TrailingPercent", 0.5).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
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
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def RiskPercent(self):
        return float(self._pRiskPercent.Value)

    @RiskPercent.setter
    def RiskPercent(self, value):
        self._pRiskPercent.Value = value

    @property
    def RewardMultiplier(self):
        return float(self._pRewardMultiplier.Value)

    @RewardMultiplier.setter
    def RewardMultiplier(self, value):
        self._pRewardMultiplier.Value = value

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
        self._peak = 0.0
        self._previous_difference = None
        self._initial_equity = Decimal.Zero

    def OnReseted(self):
        super(bitcoin_exponential_profit_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bitcoin_exponential_profit_strategy, self).OnStarted2(time)
        self._reset_state()
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowLength
        self._initial_equity = self.Portfolio.CurrentValue if self.Portfolio is not None and self.Portfolio.CurrentValue is not None else Decimal.Zero
        if self._initial_equity <= 0 or not 0.0 < self.RiskPercent < 100.0 or min(self.RewardMultiplier, self.TrailingPercent) <= 0:
            raise InvalidOperationException("Positive equity and valid risk, reward and trailing parameters are required.")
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
        if previous is None:
            return
        equity = Decimal.Add(self._initial_equity, self.PnL)
        if equity < 0:
            equity = Decimal.Zero
        risk = Decimal(self.RiskPercent)
        risk_budget = Decimal.Divide(Decimal.Multiply(equity, risk), Decimal(100))
        risk_per_unit = Decimal.Divide(Decimal.Multiply(candle.ClosePrice, risk), Decimal(100))
        step = self.Security.VolumeStep if self.Security.VolumeStep is not None else Decimal.One
        quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Divide(risk_budget, risk_per_unit), step)), step)
        if self.Security.MaxVolume is not None:
            maximum = Decimal.Multiply(Decimal.Floor(Decimal.Divide(self.Security.MaxVolume, step)), step)
            if quantity > maximum:
                quantity = maximum
        minimum = self.Security.MinVolume if self.Security.MinVolume is not None else step
        is_buy = previous <= 0 and fast > slow and quantity >= minimum
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        target = None
        if self.Position > 0 and (previous >= 0 and fast < slow or price <= self._entry_price * (1.0 - self.RiskPercent / 100.0) or price >= self._entry_price * (1.0 + self.RiskPercent * self.RewardMultiplier / 100.0) or price <= self._peak * (1.0 - self.TrailingPercent / 100.0)):
            target = Decimal.Zero
        if is_buy and self.Position <= 0:
            target = quantity
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._peak = price

    def CreateClone(self):
        return bitcoin_exponential_profit_strategy()
