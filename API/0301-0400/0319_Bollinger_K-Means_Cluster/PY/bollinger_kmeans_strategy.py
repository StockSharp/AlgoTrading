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


class bollinger_kmeans_strategy(Strategy):
    def __init__(self):
        super(bollinger_kmeans_strategy, self).__init__()
        self._pBollingerLength = self.Param("BollingerLength", 20).SetDisplay("Bollinger Length", "Bollinger Length", "Strategy")
        self._pBollingerDeviation = self.Param("BollingerDeviation", 2.0).SetDisplay("Bollinger Deviation", "Bollinger Deviation", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pKMeansHistoryLength = self.Param("KMeansHistoryLength", 50).SetDisplay("KMeans History Length", "KMeans History Length", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def BollingerLength(self):
        return int(self._pBollingerLength.Value)

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._pBollingerLength.Value = value

    @property
    def BollingerDeviation(self):
        return float(self._pBollingerDeviation.Value)

    @BollingerDeviation.setter
    def BollingerDeviation(self, value):
        self._pBollingerDeviation.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def KMeansHistoryLength(self):
        return int(self._pKMeansHistoryLength.Value)

    @KMeansHistoryLength.setter
    def KMeansHistoryLength(self, value):
        self._pKMeansHistoryLength.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._features = []

    def OnReseted(self):
        super(bollinger_kmeans_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bollinger_kmeans_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.KMeansHistoryLength < 3:
            raise InvalidOperationException("Clustering requires at least three observations.")
        self._bands = BollingerBands()
        self._bands.Length = self.BollingerLength
        self._bands.Width = Decimal(self.BollingerDeviation)
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = 14
        self._atr = AverageTrueRange()
        self._atr.Length = 14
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
            self._plot(area, self._bands)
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
        bands = process_candle(self._bands,candle)
        rsi = self._candle_value(self._rsi,candle)
        atr = self._candle_value(self._atr,candle)
        if not self._rsi.IsFormed:
            return
        price = float(candle.ClosePrice)
        self._features.append([price,rsi/100.0,float(candle.TotalVolume)])
        self._features = self._features[-self.KMeansHistoryLength:]
        if not self._bands.IsFormed or not self._atr.IsFormed or len(self._features) < self.KMeansHistoryLength or bands.MovingAverage is None or bands.UpBand is None or bands.LowBand is None:
            return
        cluster = self._cluster_state()
        buffer = max(atr*0.1,float(self.Security.PriceStep or Decimal(0)))
        self._trade_signals(price < float(bands.LowBand)-buffer and cluster < 0,price > float(bands.UpBand)+buffer and cluster > 0,
            price > float(bands.MovingAverage),price < float(bands.MovingAverage))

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

    def CreateClone(self):
        return bollinger_kmeans_strategy()
