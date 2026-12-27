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


class bb_rsi_strategy(Strategy):
    def __init__(self):
        super(bb_rsi_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBbPeriod = self.Param("BbPeriod", 20).SetDisplay("Bb Period", "Bb Period", "Strategy")
        self._pBbDeviation = self.Param("BbDeviation", 1.5).SetDisplay("Bb Deviation", "Bb Deviation", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 13).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pRsiBuyLevel = self.Param("RsiBuyLevel", 48.0).SetDisplay("Rsi Buy Level", "Rsi Buy Level", "Strategy")
        self._pRsiExitLevel = self.Param("RsiExitLevel", 52.0).SetDisplay("Rsi Exit Level", "Rsi Exit Level", "Strategy")
        self._pTrailingStep = self.Param("TrailingStep", 2.0).SetDisplay("Trailing Step", "Trailing Step", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BbPeriod(self):
        return int(self._pBbPeriod.Value)

    @BbPeriod.setter
    def BbPeriod(self, value):
        self._pBbPeriod.Value = value

    @property
    def BbDeviation(self):
        return float(self._pBbDeviation.Value)

    @BbDeviation.setter
    def BbDeviation(self, value):
        self._pBbDeviation.Value = value

    @property
    def RsiPeriod(self):
        return int(self._pRsiPeriod.Value)

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def RsiBuyLevel(self):
        return float(self._pRsiBuyLevel.Value)

    @RsiBuyLevel.setter
    def RsiBuyLevel(self, value):
        self._pRsiBuyLevel.Value = value

    @property
    def RsiExitLevel(self):
        return float(self._pRsiExitLevel.Value)

    @RsiExitLevel.setter
    def RsiExitLevel(self, value):
        self._pRsiExitLevel.Value = value

    @property
    def TrailingStep(self):
        return float(self._pTrailingStep.Value)

    @TrailingStep.setter
    def TrailingStep(self, value):
        self._pTrailingStep.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._peak = 0.0


    def OnReseted(self):
        super(bb_rsi_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bb_rsi_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)
            self._plot(self.CreateChartArea(), self._rsi)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        mean = self._candle_value(self._mean, candle)
        width = self._candle_value(self._deviation, candle) * self.BbDeviation
        rsi = self._candle_value(self._rsi, candle)
        if not self._mean.IsFormed or not self._rsi.IsFormed:
            return
        is_buy = float(candle.ClosePrice) < mean - width and rsi < self.RsiBuyLevel
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        target = None
        if self.Position > 0 and (rsi > self.RsiExitLevel or price <= self._peak * (1.0 - self.TrailingStep / 100.0)):
            target = Decimal.Zero
        if is_buy and self.Position <= 0:
            target = self.Volume
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._peak = price

    def CreateClone(self):
        return bb_rsi_strategy()
