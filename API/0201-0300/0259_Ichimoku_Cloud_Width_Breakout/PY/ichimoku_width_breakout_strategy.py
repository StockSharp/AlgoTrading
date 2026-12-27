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
from indicator_extensions import process_candle


class ichimoku_width_breakout_strategy(Strategy):
    def __init__(self):
        super(ichimoku_width_breakout_strategy, self).__init__()
        self._pTenkanPeriod = self.Param("TenkanPeriod", 9).SetDisplay("Tenkan Period", "Tenkan Period", "Strategy")
        self._pKijunPeriod = self.Param("KijunPeriod", 26).SetDisplay("Kijun Period", "Kijun Period", "Strategy")
        self._pSenkouSpanBPeriod = self.Param("SenkouSpanBPeriod", 52).SetDisplay("Senkou Span BPeriod", "Senkou Span BPeriod", "Strategy")
        self._pAvgPeriod = self.Param("AvgPeriod", 20).SetDisplay("Avg Period", "Avg Period", "Strategy")
        self._pMultiplier = self.Param("Multiplier", 2.0).SetDisplay("Multiplier", "Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pStopLoss = self.Param("StopLoss", 2.0).SetDisplay("Stop Loss", "Stop Loss", "Strategy")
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
    def AvgPeriod(self):
        return self._pAvgPeriod.Value

    @AvgPeriod.setter
    def AvgPeriod(self, value):
        self._pAvgPeriod.Value = value

    @property
    def Multiplier(self):
        return float(self._pMultiplier.Value)

    @Multiplier.setter
    def Multiplier(self, value):
        self._pMultiplier.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def StopLoss(self):
        return float(self._pStopLoss.Value)

    @StopLoss.setter
    def StopLoss(self, value):
        self._pStopLoss.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._samples = []

    def OnReseted(self):
        super(ichimoku_width_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ichimoku_width_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._cloud = Ichimoku()
        self._cloud.Tenkan.Length = self.TenkanPeriod
        self._cloud.Kijun.Length = self.KijunPeriod
        self._cloud.SenkouB.Length = self.SenkouSpanBPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(self.StopLoss), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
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
        if len(self._samples) > self.AvgPeriod:
            self._samples.pop(0)
        if len(self._samples) < self.AvgPeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        upper = mean+self.Multiplier*sd
        if not self._can_trade:
            return
        if self.Position != 0:
            if value <= mean:
                self._apply_target(0)
            return
        if sd <= 0:
            return
        side = (1 if float(candle.ClosePrice) > cloud_high else -1 if float(candle.ClosePrice) < cloud_low else 0) if value > upper else 0
        if side == 0:
            return
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return ichimoku_width_breakout_strategy()
