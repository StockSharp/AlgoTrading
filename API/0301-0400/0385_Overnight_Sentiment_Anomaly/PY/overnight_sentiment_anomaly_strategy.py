import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTimeKind, DayOfWeek, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class overnight_sentiment_anomaly_strategy(Strategy):
    def __init__(self):
        super(overnight_sentiment_anomaly_strategy, self).__init__()
        self._pEntryThreshold = self.Param("EntryThreshold", 0.4).SetDisplay("Entry Threshold", "Entry Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(4))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalHistoryFile = self.Param("SignalHistoryFile", None).SetDisplay("Signal History File", "Signal History File", "Strategy")
        self._pMaxAge = self.Param("MaxAge", TimeSpan.FromDays(1)).SetDisplay("Max Age", "Max Age", "Strategy")
        self._pSessionOpen = self.Param("SessionOpen", TimeSpan.FromHours(9)).SetDisplay("Session Open", "Session Open", "Strategy")
        self._pSessionClose = self.Param("SessionClose", TimeSpan.FromHours(16)).SetDisplay("Session Close", "Session Close", "Strategy")
        self.OrderRegistering += self._record_pending


        self._reset_state()

    @property
    def EntryThreshold(self):
        return float(self._pEntryThreshold.Value)

    @EntryThreshold.setter
    def EntryThreshold(self, value):
        self._pEntryThreshold.Value = value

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
    def MaxAge(self):
        return self._pMaxAge.Value

    @MaxAge.setter
    def MaxAge(self, value):
        self._pMaxAge.Value = value

    @property
    def SessionOpen(self):
        return self._pSessionOpen.Value

    @SessionOpen.setter
    def SessionOpen(self, value):
        self._pSessionOpen.Value = value

    @property
    def SessionClose(self):
        return self._pSessionClose.Value

    @SessionClose.setter
    def SessionClose(self, value):
        self._pSessionClose.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None


        self._observations = []
        self._observation_index = -1

        self._holding_date,self._last_entry_date = None,DateTime.MinValue

    def OnReseted(self):
        super(overnight_sentiment_anomaly_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(overnight_sentiment_anomaly_strategy, self).OnStarted2(time)
        self._reset_state()

        self._load_observations()

        if self.SessionOpen < TimeSpan.Zero or self.SessionClose <= self.SessionOpen or self.SessionClose >= TimeSpan.FromDays(1):
            raise InvalidOperationException("UTC session times must be ordered within one day.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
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



        time = candle.CloseTime.AddTicks(1)
        if time.DayOfWeek in (DayOfWeek.Saturday,DayOfWeek.Sunday) or not self._can_trade:
            return
        if self.Position > 0 and self._holding_date is not None and time.Date > self._holding_date and time.TimeOfDay >= self.SessionOpen:
            self._apply_target(0)
            self._holding_date = None
            return
        if self.Position != 0 or time.TimeOfDay < self.SessionClose or time.TimeOfDay >= self.SessionClose+self.CandleType.Arg or self._last_entry_date == time.Date:
            return
        self._last_entry_date = time.Date
        row = self._read_observation(candle.CloseTime)
        if row is None or row[0] <= self.EntryThreshold:
            return
        self._holding_date = time.Date
        self._apply_target(self.Volume)


    def _load_observations(self):
        if not self.SignalHistoryFile or not File.Exists(self.SignalHistoryFile) or self.MaxAge <= TimeSpan.Zero:
            raise InvalidOperationException("SignalHistoryFile and a positive MaxAge are required.")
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
        return row[1] if time-row[0] <= self.MaxAge else None


    def CreateClone(self):
        return overnight_sentiment_anomaly_strategy()
