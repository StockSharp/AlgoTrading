import clr

clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Configuration")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, ValueTuple, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Level1Fields
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Algo.Indicators import Correlation, PairIndicatorValue
from StockSharp.Configuration import Paths
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class correlation_mean_reversion_strategy(Strategy):
    def __init__(self):
        super(correlation_mean_reversion_strategy, self).__init__()
        self._pSecurity2Id = self.Param("Security2Id", Paths.HistoryDefaultSecurity2).SetDisplay("Security2Id", "Security2Id", "Strategy")
        self._pCorrelationPeriod = self.Param("CorrelationPeriod", 20).SetDisplay("Correlation Period", "Correlation Period", "Strategy")
        self._pLookbackPeriod = self.Param("LookbackPeriod", 20).SetDisplay("Lookback Period", "Lookback Period", "Strategy")
        self._pDeviationThreshold = self.Param("DeviationThreshold", 2.0).SetDisplay("Deviation Threshold", "Deviation Threshold", "Strategy")
        self._pExitThreshold = self.Param("ExitThreshold", 0.15).SetDisplay("Exit Threshold", "Exit Threshold", "Strategy")
        self._pDivergenceThreshold = self.Param("DivergenceThreshold", 0.003).SetDisplay("Divergence Threshold", "Divergence Threshold", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 120).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending

    @property
    def Security2Id(self):
        return self._pSecurity2Id.Value

    @Security2Id.setter
    def Security2Id(self, value):
        self._pSecurity2Id.Value = value

    @property
    def CorrelationPeriod(self):
        return self._pCorrelationPeriod.Value

    @CorrelationPeriod.setter
    def CorrelationPeriod(self, value):
        self._pCorrelationPeriod.Value = value

    @property
    def LookbackPeriod(self):
        return self._pLookbackPeriod.Value

    @LookbackPeriod.setter
    def LookbackPeriod(self, value):
        self._pLookbackPeriod.Value = value

    @property
    def DeviationThreshold(self):
        return float(self._pDeviationThreshold.Value)

    @DeviationThreshold.setter
    def DeviationThreshold(self, value):
        self._pDeviationThreshold.Value = value

    @property
    def ExitThreshold(self):
        return float(self._pExitThreshold.Value)

    @ExitThreshold.setter
    def ExitThreshold(self, value):
        self._pExitThreshold.Value = value

    @property
    def DivergenceThreshold(self):
        return float(self._pDivergenceThreshold.Value)

    @DivergenceThreshold.setter
    def DivergenceThreshold(self, value):
        self._pDivergenceThreshold.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CooldownBars(self):
        return self._pCooldownBars.Value

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        result = [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]
        if self.Security2Id:
            second = Security()
            second.Id = self.Security2Id
            result.append(ValueTuple[Security, DataType](second, self.CandleType))
        return result

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._primary = {}
        self._secondary = {}
        self._correlations = []
        self._secondary_time = DateTime.MinValue
        self._pair_time = DateTime.MinValue
        self._previous_a = None
        self._previous_b = None
        self._was_low = False
        self._cooldown = 0

    def OnReseted(self):
        super(correlation_mean_reversion_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        if not self.Security2Id or self.Security.Id.lower() == self.Security2Id.lower():
            raise InvalidOperationException("Two distinct securities are required.")
        super(correlation_mean_reversion_strategy, self).OnStarted2(time)
        self._reset_state()
        self._correlation = Correlation()
        self._correlation.Length = self.CorrelationPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        second = Security()
        second.Id = self.Security2Id
        self.SubscribeCandles(self.CandleType, security=second).Bind(self._process_secondary_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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
        self._primary[candle.OpenTime] = candle
        self._try_process_pair(candle.OpenTime)


    def _record_pending(self, order):
        self._pending_order = order

    def _process_secondary_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._secondary_time:
            return
        self._secondary_time = candle.OpenTime
        self._secondary[candle.OpenTime] = candle
        self._try_process_pair(candle.OpenTime)

    def _prune_unmatched(self):
        watermark = min(self._last_time, self._secondary_time)
        for history in (self._primary, self._secondary):
            for time in list(history):
                if time <= watermark:
                    del history[time]

    def _try_process_pair(self, time):
        if time not in self._primary or time not in self._secondary or time <= self._pair_time:
            self._prune_unmatched()
            return
        a, b = self._primary.pop(time), self._secondary.pop(time)
        self._prune_unmatched()
        self._pair_time = time
        if a.ClosePrice <= 0 or b.ClosePrice <= 0:
            raise InvalidOperationException("Paired closing prices must be positive.")
        price_a, price_b = float(a.ClosePrice), float(b.ClosePrice)
        divergence = 0 if self._previous_a is None else price_a/self._previous_a-price_b/self._previous_b
        self._previous_a, self._previous_b = price_a, price_b
        pair = ValueTuple[Decimal, Decimal](a.ClosePrice, b.ClosePrice)
        value = PairIndicatorValue[Decimal](self._correlation, pair, time)
        value.IsFinal = True
        result = self._correlation.Process(value)
        if not self._correlation.IsFormed or result.IsEmpty:
            return
        self._correlations.append(float(to_decimal(result)))
        if len(self._correlations) > self.LookbackPeriod:
            self._correlations.pop(0)
        if len(self._correlations) < self.LookbackPeriod:
            return
        mean = sum(self._correlations)/len(self._correlations)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._correlations)/len(self._correlations))
        z = (self._correlations[-1]-mean)/sd if sd > 0 else 0
        returned = self._was_low and z >= -self.DeviationThreshold
        self._was_low = z < -self.DeviationThreshold
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if z >= -self.ExitThreshold or (divergence >= -self.DivergenceThreshold/2 if self.Position > 0 else divergence <= self.DivergenceThreshold/2):
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling or not returned or sd <= 0:
            return
        side = 1 if divergence <= -self.DivergenceThreshold else -1 if divergence >= self.DivergenceThreshold else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return correlation_mean_reversion_strategy()
