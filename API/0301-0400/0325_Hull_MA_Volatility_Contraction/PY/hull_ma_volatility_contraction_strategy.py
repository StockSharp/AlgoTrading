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


class hull_ma_volatility_contraction_strategy(Strategy):
    def __init__(self):
        super(hull_ma_volatility_contraction_strategy, self).__init__()
        self._pHmaPeriod = self.Param("HmaPeriod", 9).SetDisplay("Hma Period", "Hma Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pVolatilityContractionFactor = self.Param("VolatilityContractionFactor", 2.0).SetDisplay("Volatility Contraction Factor", "Volatility Contraction Factor", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def HmaPeriod(self):
        return int(self._pHmaPeriod.Value)

    @HmaPeriod.setter
    def HmaPeriod(self, value):
        self._pHmaPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def VolatilityContractionFactor(self):
        return float(self._pVolatilityContractionFactor.Value)

    @VolatilityContractionFactor.setter
    def VolatilityContractionFactor(self, value):
        self._pVolatilityContractionFactor.Value = value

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
        self._previous_hull = None

    def OnReseted(self):
        super(hull_ma_volatility_contraction_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(hull_ma_volatility_contraction_strategy, self).OnStarted2(time)
        self._reset_state()
        self._hull = HullMovingAverage()
        self._hull.Length = self.HmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.AtrPeriod
        self._sd = StandardDeviation()
        self._sd.Length = self.AtrPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(2.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._hull)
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
        hull = self._candle_value(self._hull,candle)
        atr = self._candle_value(self._atr,candle)
        prior = self._previous_hull
        if self._hull.IsFormed:
            self._previous_hull = hull
        if not self._atr.IsFormed:
            return
        mean = self._number_value(self._mean,atr,candle.OpenTime)
        sd = self._number_value(self._sd,atr,candle.OpenTime)
        if not self._hull.IsFormed or prior is None or not self._mean.IsFormed or not self._sd.IsFormed:
            return
        contraction = atr < mean-self.VolatilityContractionFactor*sd
        self._trade_signals(hull > prior and contraction,hull < prior and contraction,hull < prior,hull > prior)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            return
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)

    def CreateClone(self):
        return hull_ma_volatility_contraction_strategy()
