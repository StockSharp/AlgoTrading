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


class williams_percent_r_with_momentum_strategy(Strategy):
    def __init__(self):
        super(williams_percent_r_with_momentum_strategy, self).__init__()
        self._pWilliamsRPeriod = self.Param("WilliamsRPeriod", 14).SetDisplay("Williams RPeriod", "Williams RPeriod", "Strategy")
        self._pMomentumPeriod = self.Param("MomentumPeriod", 14).SetDisplay("Momentum Period", "Momentum Period", "Strategy")
        self._pWilliamsROversold = self.Param("WilliamsROversold", -80.0).SetDisplay("Williams ROversold", "Williams ROversold", "Strategy")
        self._pWilliamsROverbought = self.Param("WilliamsROverbought", -20.0).SetDisplay("Williams ROverbought", "Williams ROverbought", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def WilliamsRPeriod(self):
        return int(self._pWilliamsRPeriod.Value)

    @WilliamsRPeriod.setter
    def WilliamsRPeriod(self, value):
        self._pWilliamsRPeriod.Value = value

    @property
    def MomentumPeriod(self):
        return int(self._pMomentumPeriod.Value)

    @MomentumPeriod.setter
    def MomentumPeriod(self, value):
        self._pMomentumPeriod.Value = value

    @property
    def WilliamsROversold(self):
        return float(self._pWilliamsROversold.Value)

    @WilliamsROversold.setter
    def WilliamsROversold(self, value):
        self._pWilliamsROversold.Value = value

    @property
    def WilliamsROverbought(self):
        return float(self._pWilliamsROverbought.Value)

    @WilliamsROverbought.setter
    def WilliamsROverbought(self, value):
        self._pWilliamsROverbought.Value = value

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


    def OnReseted(self):
        super(williams_percent_r_with_momentum_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(williams_percent_r_with_momentum_strategy, self).OnStarted2(time)
        self._reset_state()
        self._williams = WilliamsR()
        self._williams.Length = self.WilliamsRPeriod
        self._momentum = Momentum()
        self._momentum.Length = self.MomentumPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.MomentumPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(1.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._williams)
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
        r = self._candle_value(self._williams,candle)
        momentum = self._candle_value(self._momentum,candle)
        if not self._momentum.IsFormed:
            return
        mean = self._number_value(self._mean,momentum,candle.OpenTime)
        if not self._williams.IsFormed or not self._mean.IsFormed or not self._can_trade:
            return
        side = 1 if r < self.WilliamsROversold and momentum > mean else -1 if r > self.WilliamsROverbought and momentum <= mean else 0
        position = float(self.Position)
        if side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        elif position > 0 and r > -50 or position < 0 and r < -50:
            self._apply_target(0)

    def CreateClone(self):
        return williams_percent_r_with_momentum_strategy()
