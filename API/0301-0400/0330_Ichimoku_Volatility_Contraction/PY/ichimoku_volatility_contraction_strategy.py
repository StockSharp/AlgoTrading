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


class ichimoku_volatility_contraction_strategy(Strategy):
    def __init__(self):
        super(ichimoku_volatility_contraction_strategy, self).__init__()
        self._pTenkanPeriod = self.Param("TenkanPeriod", 9).SetDisplay("Tenkan Period", "Tenkan Period", "Strategy")
        self._pKijunPeriod = self.Param("KijunPeriod", 26).SetDisplay("Kijun Period", "Kijun Period", "Strategy")
        self._pSenkouSpanBPeriod = self.Param("SenkouSpanBPeriod", 52).SetDisplay("Senkou Span BPeriod", "Senkou Span BPeriod", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pDeviationFactor = self.Param("DeviationFactor", 2.0).SetDisplay("Deviation Factor", "Deviation Factor", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def TenkanPeriod(self):
        return int(self._pTenkanPeriod.Value)

    @TenkanPeriod.setter
    def TenkanPeriod(self, value):
        self._pTenkanPeriod.Value = value

    @property
    def KijunPeriod(self):
        return int(self._pKijunPeriod.Value)

    @KijunPeriod.setter
    def KijunPeriod(self, value):
        self._pKijunPeriod.Value = value

    @property
    def SenkouSpanBPeriod(self):
        return int(self._pSenkouSpanBPeriod.Value)

    @SenkouSpanBPeriod.setter
    def SenkouSpanBPeriod(self, value):
        self._pSenkouSpanBPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def DeviationFactor(self):
        return float(self._pDeviationFactor.Value)

    @DeviationFactor.setter
    def DeviationFactor(self, value):
        self._pDeviationFactor.Value = value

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
        super(ichimoku_volatility_contraction_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ichimoku_volatility_contraction_strategy, self).OnStarted2(time)
        self._reset_state()
        self._cloud = Ichimoku()
        self._cloud.Tenkan.Length = self.TenkanPeriod
        self._cloud.Kijun.Length = self.KijunPeriod
        self._cloud.SenkouB.Length = self.SenkouSpanBPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.AtrPeriod
        self._sd = StandardDeviation()
        self._sd.Length = self.AtrPeriod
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
            self._plot(area, self._cloud)
            self._plot(self.CreateChartArea(), self._atr)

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
        cloud = process_candle(self._cloud,candle)
        atr = self._candle_value(self._atr,candle)
        if not self._atr.IsFormed:
            return
        mean = self._number_value(self._mean,atr,candle.OpenTime)
        sd = self._number_value(self._sd,atr,candle.OpenTime)
        if not self._cloud.IsFormed or not self._mean.IsFormed or not self._sd.IsFormed or cloud.Kijun is None or cloud.Tenkan is None or cloud.SenkouA is None or cloud.SenkouB is None:
            return
        kijun,tenkan,a,b = float(cloud.Kijun),float(cloud.Tenkan),float(cloud.SenkouA),float(cloud.SenkouB)
        price = float(candle.ClosePrice)
        contraction = atr <= mean-self.DeviationFactor*sd
        self._trade_signals(contraction and price > max(a,b) and tenkan > kijun,contraction and price < min(a,b) and tenkan < kijun,
            price < min(a,b) or price < kijun,price > max(a,b) or price > kijun)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if (side > 0 and position <= 0) or (side < 0 and position >= 0):
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        elif (position > 0 and close_long) or (position < 0 and close_short):
            self._apply_target(0)

    def CreateClone(self):
        return ichimoku_volatility_contraction_strategy()
