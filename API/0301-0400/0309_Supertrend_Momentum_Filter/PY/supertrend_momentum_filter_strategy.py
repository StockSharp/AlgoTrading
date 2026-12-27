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
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class supertrend_momentum_filter_strategy(Strategy):
    def __init__(self):
        super(supertrend_momentum_filter_strategy, self).__init__()
        self._pSupertrendPeriod = self.Param("SupertrendPeriod", 10).SetDisplay("Supertrend Period", "Supertrend Period", "Strategy")
        self._pSupertrendMultiplier = self.Param("SupertrendMultiplier", 3.0).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy")
        self._pMomentumPeriod = self.Param("MomentumPeriod", 14).SetDisplay("Momentum Period", "Momentum Period", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 84).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def SupertrendPeriod(self):
        return int(self._pSupertrendPeriod.Value)

    @SupertrendPeriod.setter
    def SupertrendPeriod(self, value):
        self._pSupertrendPeriod.Value = value

    @property
    def SupertrendMultiplier(self):
        return float(self._pSupertrendMultiplier.Value)

    @SupertrendMultiplier.setter
    def SupertrendMultiplier(self, value):
        self._pSupertrendMultiplier.Value = value

    @property
    def MomentumPeriod(self):
        return int(self._pMomentumPeriod.Value)

    @MomentumPeriod.setter
    def MomentumPeriod(self, value):
        self._pMomentumPeriod.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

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

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._previous_momentum = None

    def OnReseted(self):
        super(supertrend_momentum_filter_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(supertrend_momentum_filter_strategy, self).OnStarted2(time)
        self._reset_state()
        self._trend = SuperTrend()
        self._trend.Length = self.SupertrendPeriod
        self._trend.Multiplier = Decimal(self.SupertrendMultiplier)
        self._momentum = Momentum()
        self._momentum.Length = self.MomentumPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._trend)
            self._plot(self.CreateChartArea(), self._momentum)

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
        line = self._candle_value(self._trend,candle)
        momentum = self._candle_value(self._momentum,candle)
        if not self._trend.IsFormed or not self._momentum.IsFormed:
            return
        previous = self._previous_momentum
        self._previous_momentum = momentum
        if previous is None:
            return
        price = float(candle.ClosePrice)
        self._trade_signals(price > line and momentum >= 0 and momentum > previous,
                            price < line and momentum <= 0 and momentum < previous,
                            price < line or momentum < previous,price > line or momentum > previous)

    def _trade_signals(self, long_signal, short_signal, close_long, close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if close_long if self.Position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling:
            return
        side = 1 if long_signal else -1 if short_signal else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return supertrend_momentum_filter_strategy()
