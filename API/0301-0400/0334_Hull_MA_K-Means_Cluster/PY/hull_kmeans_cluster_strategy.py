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


class hull_kmeans_cluster_strategy(Strategy):
    def __init__(self):
        super(hull_kmeans_cluster_strategy, self).__init__()
        self._pHullPeriod = self.Param("HullPeriod", 9).SetDisplay("Hull Period", "Hull Period", "Strategy")
        self._pClusterDataLength = self.Param("ClusterDataLength", 50).SetDisplay("Cluster Data Length", "Cluster Data Length", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 2.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def HullPeriod(self):
        return int(self._pHullPeriod.Value)

    @HullPeriod.setter
    def HullPeriod(self, value):
        self._pHullPeriod.Value = value

    @property
    def ClusterDataLength(self):
        return int(self._pClusterDataLength.Value)

    @ClusterDataLength.setter
    def ClusterDataLength(self, value):
        self._pClusterDataLength.Value = value

    @property
    def RsiPeriod(self):
        return int(self._pRsiPeriod.Value)

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._features = []
        self._previous_hull = self._previous_price = None
        self._latest_atr = self._fill_price = self._stop_distance = 0.0

    def OnReseted(self):
        super(hull_kmeans_cluster_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(hull_kmeans_cluster_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.ClusterDataLength < 3:
            raise InvalidOperationException("Clustering requires at least three observations.")
        self._hull = HullMovingAverage()
        self._hull.Length = self.HullPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        hull = self._candle_value(self._hull,candle)
        rsi = self._candle_value(self._rsi,candle)
        self._latest_atr = self._candle_value(self._atr,candle)
        prior_hull,prior_price = self._previous_hull,self._previous_price
        price = float(candle.ClosePrice)
        self._previous_price = price
        if self._hull.IsFormed:
            self._previous_hull = hull
        if not self._rsi.IsFormed or prior_price is None or prior_price <= 0:
            return
        self._features.append([(price-prior_price)/prior_price,rsi/100.0,float(candle.TotalVolume)])
        self._features = self._features[-self.ClusterDataLength:]
        if len(self._features) < self.ClusterDataLength or not self._hull.IsFormed or not self._atr.IsFormed or prior_hull is None:
            return
        cluster = self._cluster_state()
        stopped = self._stop_distance > 0 and (price <= self._fill_price-self._stop_distance if self.Position > 0 else price >= self._fill_price+self._stop_distance)
        self._trade_signals(hull > prior_hull and cluster > 0,hull < prior_hull and cluster < 0,hull < prior_hull or stopped,hull > prior_hull or stopped)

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

    def _cluster_state(self):
        rows = [list(row) for row in self._features]
        for feature in range(3):
            minimum = min(row[feature] for row in rows)
            span = max(row[feature] for row in rows)-minimum
            for row in rows:
                row[feature] = (row[feature]-minimum)/span if span > 0 else 0.5
        ordered = sorted(rows,key=lambda row:(row[0]+row[1],row[2]))
        centers = [list(ordered[0]),list(ordered[len(ordered)//2]),list(ordered[-1])]
        def nearest(row):
            best,distance = 0,float("inf")
            for c in range(3):
                squared = sum((row[j]-centers[c][j])**2 for j in range(3))
                if squared < distance:
                    best,distance = c,squared
            return best
        for iteration in range(32):
            sums,counts = [[0.0]*3 for _ in range(3)],[0]*3
            for row in rows:
                c = nearest(row)
                counts[c] += 1
                for j in range(3):
                    sums[c][j] += row[j]
            changed = False
            for c in range(3):
                if counts[c] == 0:
                    continue
                for j in range(3):
                    coordinate = sums[c][j]/counts[c]
                    changed = changed or coordinate != centers[c][j]
                    centers[c][j] = coordinate
            if not changed:
                break
        current = nearest(rows[-1])
        ranking = sorted(range(3),key=lambda c:(centers[c][0]+centers[c][1],centers[c][2]))
        return -1 if current == ranking[0] else 1 if current == ranking[2] else 0

    def _record_fill(self,subscription,trade):
        if self.Position != 0:
            self._fill_price = float(trade.Trade.TradePrice)
            self._stop_distance = self._latest_atr*self.AtrMultiplier

    def CreateClone(self):
        return hull_kmeans_cluster_strategy()
