import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class donchian_with_sentiment_spike_strategy(Strategy):
    def __init__(self):
        super(donchian_with_sentiment_spike_strategy, self).__init__()
        self._pDonchianPeriod = self.Param("DonchianPeriod", 20).SetDisplay("Donchian Period", "Donchian Period", "Strategy")
        self._pSentimentPeriod = self.Param("SentimentPeriod", 20).SetDisplay("Sentiment Period", "Sentiment Period", "Strategy")
        self._pSentimentMultiplier = self.Param("SentimentMultiplier", 2.0).SetDisplay("Sentiment Multiplier", "Sentiment Multiplier", "Strategy")
        self._pStopLoss = self.Param("StopLoss", 2.0).SetDisplay("Stop Loss", "Stop Loss", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalHistoryFile = self.Param("SignalHistoryFile", None).SetDisplay("Signal History File", "Signal History File", "Strategy")
        self._pSignalMaxAge = self.Param("SignalMaxAge", TimeSpan.FromDays(1)).SetDisplay("Signal Max Age", "Signal Max Age", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def DonchianPeriod(self):
        return int(self._pDonchianPeriod.Value)

    @DonchianPeriod.setter
    def DonchianPeriod(self, value):
        self._pDonchianPeriod.Value = value

    @property
    def SentimentPeriod(self):
        return int(self._pSentimentPeriod.Value)

    @SentimentPeriod.setter
    def SentimentPeriod(self, value):
        self._pSentimentPeriod.Value = value

    @property
    def SentimentMultiplier(self):
        return float(self._pSentimentMultiplier.Value)

    @SentimentMultiplier.setter
    def SentimentMultiplier(self, value):
        self._pSentimentMultiplier.Value = value

    @property
    def StopLoss(self):
        return float(self._pStopLoss.Value)

    @StopLoss.setter
    def StopLoss(self, value):
        self._pStopLoss.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SignalHistoryFile(self):
        return self._pSignalHistoryFile.Value

    @SignalHistoryFile.setter
    def SignalHistoryFile(self, value):
        self._pSignalHistoryFile.Value = value

    @property
    def SignalMaxAge(self):
        return self._pSignalMaxAge.Value

    @SignalMaxAge.setter
    def SignalMaxAge(self, value):
        self._pSignalMaxAge.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._observations = []
        self._observation_index = -1
        self._previous_high = self._previous_low = None

    def OnReseted(self):
        super(donchian_with_sentiment_spike_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(donchian_with_sentiment_spike_strategy, self).OnStarted2(time)
        self._reset_state()
        self._load_observations()
        self._high = Highest()
        self._high.Length = self.DonchianPeriod
        self._low = Lowest()
        self._low.Length = self.DonchianPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.SentimentPeriod
        self._sd = StandardDeviation()
        self._sd.Length = self.SentimentPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(self.StopLoss), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        high = self._number_value(self._high,float(candle.HighPrice),candle.OpenTime)
        low = self._number_value(self._low,float(candle.LowPrice),candle.OpenTime)
        upper,lower = self._previous_high,self._previous_low
        if self._high.IsFormed and self._low.IsFormed:
            self._previous_high,self._previous_low = high,low
        row = self._read_observation(candle.OpenTime)
        if row is None:
            self._trade_signals(False,False,True,True)
            return
        mean = self._number_value(self._mean,row[0],candle.OpenTime)
        sd = self._number_value(self._sd,row[0],candle.OpenTime)
        if not self._mean.IsFormed or not self._sd.IsFormed or upper is None or lower is None:
            return
        price = float(candle.ClosePrice)
        self._trade_signals(price > upper and row[0] > mean+self.SentimentMultiplier*sd,
            price < lower and row[0] < mean-self.SentimentMultiplier*sd,
            price < (upper+lower)/2.0 or row[0] < 0,price > (upper+lower)/2.0 or row[0] > 0)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if (side > 0 and position <= 0) or (side < 0 and position >= 0):
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        elif (position > 0 and close_long) or (position < 0 and close_short):
            self._apply_target(0)

    def _load_observations(self):
        if not self.SignalHistoryFile or not File.Exists(self.SignalHistoryFile) or self.SignalMaxAge <= TimeSpan.Zero:
            raise InvalidOperationException("SignalHistoryFile and a positive SignalMaxAge are required.")
        lines = list(File.ReadAllLines(self.SignalHistoryFile))
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,Sentiment":
            raise InvalidOperationException("SignalHistoryFile has an invalid header or contains no observations.")
        keys = set()
        for line in lines[1:]:
            cells = [cell.strip() for cell in line.split(",")]
            if len(cells) != 3:
                raise InvalidOperationException("SignalHistoryFile contains an invalid row.")
            try:
                published = DateTime.ParseExact(cells[0],"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)
                values = [float(Decimal.Parse(cell,NumberStyles.Float,CultureInfo.InvariantCulture)) for cell in cells[2:]]
            except:
                raise InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or numeric factor.")
            key = (published.Ticks,cells[1].upper())
            if published.Kind != DateTimeKind.Utc or not cells[1] or key in keys:
                raise InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or duplicate observation.")
            keys.add(key)
            if values[0] < -1 or values[0] > 1:
                raise InvalidOperationException("SignalHistoryFile contains an out-of-range factor.")
            if cells[1].upper() == self.Security.Id.upper():
                self._observations.append((published,values))
        self._observations.sort(key=lambda row:row[0].Ticks)

    def _read_observation(self,time):
        while self._observation_index+1 < len(self._observations) and self._observations[self._observation_index+1][0] <= time:
            self._observation_index += 1
        if self._observation_index < 0:
            return None
        row = self._observations[self._observation_index]
        return row[1] if time-row[0] <= self.SignalMaxAge else None

    def CreateClone(self):
        return donchian_with_sentiment_spike_strategy()
