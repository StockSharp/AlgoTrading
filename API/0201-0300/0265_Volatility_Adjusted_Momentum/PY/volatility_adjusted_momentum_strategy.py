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
from StockSharp.Algo.Indicators import Momentum, AverageTrueRange
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, to_decimal


class volatility_adjusted_momentum_strategy(Strategy):
    def __init__(self):
        super(volatility_adjusted_momentum_strategy, self).__init__()
        self._pMomentumPeriod = self.Param("MomentumPeriod", 14).SetDisplay("Momentum Period", "Momentum Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pLookbackPeriod = self.Param("LookbackPeriod", 20).SetDisplay("Lookback Period", "Lookback Period", "Strategy")
        self._pDeviationMultiplier = self.Param("DeviationMultiplier", 2.0).SetDisplay("Deviation Multiplier", "Deviation Multiplier", "Strategy")
        self._pStopLoss = self.Param("StopLoss", Unit(2, UnitTypes.Absolute)).SetDisplay("Stop Loss", "Stop Loss", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending

    @property
    def MomentumPeriod(self):
        return self._pMomentumPeriod.Value

    @MomentumPeriod.setter
    def MomentumPeriod(self, value):
        self._pMomentumPeriod.Value = value

    @property
    def AtrPeriod(self):
        return self._pAtrPeriod.Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def LookbackPeriod(self):
        return self._pLookbackPeriod.Value

    @LookbackPeriod.setter
    def LookbackPeriod(self, value):
        self._pLookbackPeriod.Value = value

    @property
    def DeviationMultiplier(self):
        return float(self._pDeviationMultiplier.Value)

    @DeviationMultiplier.setter
    def DeviationMultiplier(self, value):
        self._pDeviationMultiplier.Value = value

    @property
    def StopLoss(self):
        return self._pStopLoss.Value

    @StopLoss.setter
    def StopLoss(self, value):
        self._pStopLoss.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._samples = []

    def OnReseted(self):
        super(volatility_adjusted_momentum_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(volatility_adjusted_momentum_strategy, self).OnStarted2(time)
        self._reset_state()
        self._momentum = Momentum()
        self._momentum.Length = self.MomentumPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), self.StopLoss, isStopTrailing=True, useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quote = Subscription(DataType.Level1, self.Security)
            quote.MarketData.BuildField = field
            self.SubscribeLevel1(quote).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._momentum)
            self._plot(self.CreateChartArea(), self._atr)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        momentum = self._candle_value(self._momentum, candle)
        atr = self._candle_value(self._atr, candle)
        if not self._momentum.IsFormed or not self._atr.IsFormed or atr <= 0:
            return
        indicator_value = momentum/atr
        value = indicator_value
        self._samples.append(value)
        if len(self._samples) > self.LookbackPeriod:
            self._samples.pop(0)
        if len(self._samples) < self.LookbackPeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        lower, upper = mean-self.DeviationMultiplier*sd, mean+self.DeviationMultiplier*sd
        if not self._can_trade:
            return
        if self.Position != 0:
            if value <= mean if self.Position > 0 else value >= mean:
                self._apply_target(0)
            return
        if sd <= 0:
            return
        side = 1 if value > 0 and value > upper else -1 if value < 0 and value < lower else 0
        if side == 0:
            return
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return volatility_adjusted_momentum_strategy()
