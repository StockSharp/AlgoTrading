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


class earnings_announcement_reversal_strategy(Strategy):
    def __init__(self):
        super(earnings_announcement_reversal_strategy, self).__init__()
        self._pLookbackDays = self.Param("LookbackDays", 5).SetDisplay("Lookback Days", "Lookback Days", "Strategy")
        self._pHoldingDays = self.Param("HoldingDays", 3).SetDisplay("Holding Days", "Holding Days", "Strategy")
        self._pReversalThreshold = self.Param("ReversalThreshold", 1.2).SetDisplay("Reversal Threshold", "Reversal Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pEarningsCalendarFile = self.Param("EarningsCalendarFile", None).SetDisplay("Earnings Calendar File", "Earnings Calendar File", "Strategy")
        self.OrderRegistering += self._record_pending


        self._reset_state()

    @property
    def LookbackDays(self):
        return int(self._pLookbackDays.Value)

    @LookbackDays.setter
    def LookbackDays(self, value):
        self._pLookbackDays.Value = value

    @property
    def HoldingDays(self):
        return int(self._pHoldingDays.Value)

    @HoldingDays.setter
    def HoldingDays(self, value):
        self._pHoldingDays.Value = value

    @property
    def ReversalThreshold(self):
        return float(self._pReversalThreshold.Value)

    @ReversalThreshold.setter
    def ReversalThreshold(self, value):
        self._pReversalThreshold.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def EarningsCalendarFile(self):
        return self._pEarningsCalendarFile.Value

    @EarningsCalendarFile.setter
    def EarningsCalendarFile(self, value):
        self._pEarningsCalendarFile.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None


        self._events,self._seen,self._daily_closes,self._due = [],set(),{},None


    def OnReseted(self):
        super(earnings_announcement_reversal_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(earnings_announcement_reversal_strategy, self).OnStarted2(time)
        self._reset_state()


        if not self.EarningsCalendarFile or not File.Exists(self.EarningsCalendarFile):
            raise InvalidOperationException("EarningsCalendarFile is required; earnings and buybacks cannot be inferred from OHLC.")
        lines = list(File.ReadAllLines(self.EarningsCalendarFile))
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,EventDate,BuybackActive":
            raise InvalidOperationException("EarningsCalendarFile requires PublishedAt,SecurityId,EventDate,BuybackActive.")
        keys = set()
        for line in lines[1:]:
            row = [cell.strip() for cell in line.split(",")]
            if len(row) != 4:
                raise InvalidOperationException("EarningsCalendarFile contains an invalid row.")
            try:
                published = DateTime.ParseExact(row[0],"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)
                date = DateTime.ParseExact(row[2],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            except:
                raise InvalidOperationException("EarningsCalendarFile contains an invalid date.")
            key = (published.Ticks,row[1].upper(),date.Ticks)
            if published.Kind != DateTimeKind.Utc or not row[1] or row[3] not in ("0","1") or key in keys:
                raise InvalidOperationException("EarningsCalendarFile contains an invalid or duplicate publication.")
            keys.add(key)
            if row[1].upper() == self.Security.Id.upper():
                self._events.append((published,date,row[3] == "1"))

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



        date = candle.OpenTime.Date
        if date.DayOfWeek in (DayOfWeek.Saturday,DayOfWeek.Sunday):
            return
        self._daily_closes[date] = float(candle.ClosePrice)
        if not self._can_trade:
            return
        if self.Position != 0:
            if self._due is not None and date >= self._due:
                self._apply_target(0)
                self._due = None
            return
        known = {}
        for row in sorted(self._events,key=lambda row:row[0].Ticks):
            if row[0] <= candle.CloseTime:
                known[row[1]] = row
        for event_date in sorted(known):
            row = known[event_date]
            if event_date in self._seen or date != event_date:
                continue
            closes = [value for day,value in sorted(self._daily_closes.items()) if day < date]
            if len(closes) <= self.LookbackDays:
                continue
            change = (closes[-1]/closes[-self.LookbackDays-1]-1.0)*100.0
            if abs(change) < self.ReversalThreshold or change == 0:
                continue
            self._due = self._business_day(event_date,self.HoldingDays)
            self._seen.add(event_date)
            self._apply_target(Decimal.Negate(self.Volume) if change > 0 else self.Volume)
            break


    @staticmethod
    def _business_day(date,offset):
        while offset != 0:
            step = 1 if offset > 0 else -1
            date = date.AddDays(step)
            if date.DayOfWeek not in (DayOfWeek.Saturday,DayOfWeek.Sunday):
                offset -= step
        return date


    def CreateClone(self):
        return earnings_announcement_reversal_strategy()
