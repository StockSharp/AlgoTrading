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
from StockSharp.Algo.Indicators import SuperTrend
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, to_decimal


class supertrend_distance_breakout_strategy(Strategy):
    def __init__(self):
        super(supertrend_distance_breakout_strategy, self).__init__()
        self._pSupertrendPeriod = self.Param("SupertrendPeriod", 10).SetDisplay("Supertrend Period", "Supertrend Period", "Strategy")
        self._pSupertrendMultiplier = self.Param("SupertrendMultiplier", 3.0).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy")
        self._pLookbackPeriod = self.Param("LookbackPeriod", 20).SetDisplay("Lookback Period", "Lookback Period", "Strategy")
        self._pDeviationMultiplier = self.Param("DeviationMultiplier", 2.0).SetDisplay("Deviation Multiplier", "Deviation Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending

    @property
    def SupertrendPeriod(self):
        return self._pSupertrendPeriod.Value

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
        self._negative_samples = []

    def OnReseted(self):
        super(supertrend_distance_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(supertrend_distance_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._line = SuperTrend()
        self._line.Length = self.SupertrendPeriod
        self._line.Multiplier = Decimal(self.SupertrendMultiplier)
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(2), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quote = Subscription(DataType.Level1, self.Security)
            quote.MarketData.BuildField = field
            self.SubscribeLevel1(quote).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._line)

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
        indicator_value = self._candle_value(self._line, candle)
        if not self._line.IsFormed:
            return
        line = indicator_value
        indicator_value = float(candle.ClosePrice)-line
        value = indicator_value
        self._samples.append(max(value, 0))
        if len(self._samples) > self.LookbackPeriod:
            self._samples.pop(0)
        self._negative_samples.append(max(-value, 0))
        if len(self._negative_samples) > self.LookbackPeriod:
            self._negative_samples.pop(0)
        if len(self._samples) < self.LookbackPeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        upper = mean+self.DeviationMultiplier*sd
        negative_mean = sum(self._negative_samples)/len(self._negative_samples)
        negative_sd = Math.Sqrt(sum((v-negative_mean)**2 for v in self._negative_samples)/len(self._negative_samples))
        if not self._can_trade:
            return
        if self.Position != 0:
            if max(value, 0) < mean if self.Position > 0 else max(-value, 0) < negative_mean:
                self._apply_target(0)
            return
        if sd <= 0 and negative_sd <= 0:
            return
        side = 1 if value > 0 and value > upper else -1 if value < 0 and -value > negative_mean+self.DeviationMultiplier*negative_sd else 0
        if side == 0:
            return
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return supertrend_distance_breakout_strategy()
