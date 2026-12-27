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
from StockSharp.Algo.Indicators import Ichimoku
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class ichimoku_cloud_width_mean_reversion_strategy(Strategy):
    def __init__(self):
        super(ichimoku_cloud_width_mean_reversion_strategy, self).__init__()
        self._pTenkanPeriod = self.Param("TenkanPeriod", 9).SetDisplay("Tenkan Period", "Tenkan Period", "Strategy")
        self._pKijunPeriod = self.Param("KijunPeriod", 26).SetDisplay("Kijun Period", "Kijun Period", "Strategy")
        self._pSenkouSpanBPeriod = self.Param("SenkouSpanBPeriod", 52).SetDisplay("Senkou Span BPeriod", "Senkou Span BPeriod", "Strategy")
        self._pLookbackPeriod = self.Param("LookbackPeriod", 20).SetDisplay("Lookback Period", "Lookback Period", "Strategy")
        self._pDeviationMultiplier = self.Param("DeviationMultiplier", 2.0).SetDisplay("Deviation Multiplier", "Deviation Multiplier", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 1200).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending

    @property
    def TenkanPeriod(self):
        return self._pTenkanPeriod.Value

    @TenkanPeriod.setter
    def TenkanPeriod(self, value):
        self._pTenkanPeriod.Value = value

    @property
    def KijunPeriod(self):
        return self._pKijunPeriod.Value

    @KijunPeriod.setter
    def KijunPeriod(self, value):
        self._pKijunPeriod.Value = value

    @property
    def SenkouSpanBPeriod(self):
        return self._pSenkouSpanBPeriod.Value

    @SenkouSpanBPeriod.setter
    def SenkouSpanBPeriod(self, value):
        self._pSenkouSpanBPeriod.Value = value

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
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._samples = []
        self._cooldown = 0
        self._was_below = False
        self._was_above = False
        self._has_band = False

    def OnReseted(self):
        super(ichimoku_cloud_width_mean_reversion_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ichimoku_cloud_width_mean_reversion_strategy, self).OnStarted2(time)
        self._reset_state()
        self._cloud = Ichimoku()
        self._cloud.Tenkan.Length = self.TenkanPeriod
        self._cloud.Kijun.Length = self.KijunPeriod
        self._cloud.SenkouB.Length = self.SenkouSpanBPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quote = Subscription(DataType.Level1, self.Security)
            quote.MarketData.BuildField = field
            self.SubscribeLevel1(quote).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._cloud)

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
        cloud = process_candle(self._cloud, candle)
        if not self._cloud.IsFormed or cloud.SenkouA is None or cloud.SenkouB is None:
            return
        span_a, span_b = float(cloud.SenkouA), float(cloud.SenkouB)
        cloud_low, cloud_high = min(span_a, span_b), max(span_a, span_b)
        indicator_value = abs(span_a-span_b)
        value = indicator_value
        self._samples.append(value)
        if len(self._samples) > self.LookbackPeriod:
            self._samples.pop(0)
        if len(self._samples) < self.LookbackPeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        lower, upper = mean-self.DeviationMultiplier*sd, mean+self.DeviationMultiplier*sd
        returned_from_low = self._has_band and self._was_below and value >= lower
        returned_from_high = self._has_band and self._was_above and value <= upper
        self._was_below, self._was_above = value < lower, value > upper
        self._has_band = True
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if value >= mean if self.Position > 0 else value <= mean:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling or sd <= 0:
            return
        side = (1 if float(candle.ClosePrice) > cloud_high else -1 if float(candle.ClosePrice) < cloud_low else 0) if returned_from_low or returned_from_high else 0
        if side == 0:
            return
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        self._cooldown = self.CooldownBars

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return ichimoku_cloud_width_mean_reversion_strategy()
