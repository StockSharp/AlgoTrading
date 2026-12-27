import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, Nullable, InvalidOperationException
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Messages import DataType, CandleStates, Sides, OrderStates
from StockSharp.Algo.Strategies import Strategy

class bitcoin_leverage_sentiment_strategy(Strategy):
    """Trades population Z-score crossings of timestamped published Bitcoin long/short ratios."""

    def __init__(self):
        super(bitcoin_leverage_sentiment_strategy, self).__init__()
        self._settings = {}
        self._settings["RatioHistoryFile"] = self.Param("RatioHistoryFile", "").SetDisplay("RatioHistoryFile", "UTF-8 CSV of publication Time and positive LongShortRatio.", "Parameters")
        self._settings["ZLength"] = self.Param("ZLength", 252).SetDisplay("ZLength", "Number of published ratio observations in the population Z-score.", "Parameters")
        self._settings["LongEntry"] = self.Param("LongEntry", Decimal.One).SetDisplay("LongEntry", "Strict upward long-entry Z-score crossing.", "Parameters")
        self._settings["LongExit"] = self.Param("LongExit", Decimal.Parse("-1.618")).SetDisplay("LongExit", "Strict downward long-exit Z-score crossing.", "Parameters")
        self._settings["ShortEntry"] = self.Param("ShortEntry", Decimal.Parse("-1.618")).SetDisplay("ShortEntry", "Strict downward short-entry Z-score crossing.", "Parameters")
        self._settings["ShortExit"] = self.Param("ShortExit", Decimal.One).SetDisplay("ShortExit", "Strict upward short-exit Z-score crossing.", "Parameters")
        self._settings["TradeDirection"] = self.Param[Nullable[Sides]]("TradeDirection", Nullable[Sides]()).SetDisplay("TradeDirection", "Allowed entry side, or both when null.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished price candles used to consume already published ratios.", "Parameters")
        self._ratios = []
        self._observations = []
        self._cursor = 0
        self._last_time = DateTime.MinValue
        self._last_z = None
        self._pending = None
        self.OrderRegistering += self._remember_order

    @property
    def RatioHistoryFile(self):
        return self._settings["RatioHistoryFile"].Value

    @RatioHistoryFile.setter
    def RatioHistoryFile(self, value):
        self._settings["RatioHistoryFile"].Value = value

    @property
    def ZLength(self):
        return self._settings["ZLength"].Value

    @ZLength.setter
    def ZLength(self, value):
        self._settings["ZLength"].Value = value

    @property
    def LongEntry(self):
        return self._settings["LongEntry"].Value

    @LongEntry.setter
    def LongEntry(self, value):
        self._settings["LongEntry"].Value = value

    @property
    def LongExit(self):
        return self._settings["LongExit"].Value

    @LongExit.setter
    def LongExit(self, value):
        self._settings["LongExit"].Value = value

    @property
    def ShortEntry(self):
        return self._settings["ShortEntry"].Value

    @ShortEntry.setter
    def ShortEntry(self, value):
        self._settings["ShortEntry"].Value = value

    @property
    def ShortExit(self):
        return self._settings["ShortExit"].Value

    @ShortExit.setter
    def ShortExit(self, value):
        self._settings["ShortExit"].Value = value

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        if not self.RatioHistoryFile or not File.Exists(self.RatioHistoryFile):
            raise InvalidOperationException("RatioHistoryFile must name a published long/short ratio CSV; price candles cannot replace sentiment data.")
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bitcoin_leverage_sentiment_strategy, self).OnReseted()
        self._ratios = []
        self._observations = []
        self._cursor = 0
        self._last_time = DateTime.MinValue
        self._last_z = None
        self._pending = None

    def OnStarted2(self, time):
        if self.ZLength < 2 or self.LongExit >= self.LongEntry or self.ShortEntry >= self.ShortExit:
            raise InvalidOperationException("At least two observations and ordered thresholds are required.")
        if self.TradeDirection is not None and self.TradeDirection not in (Sides.Buy, Sides.Sell):
            raise InvalidOperationException("Unsupported entry direction.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise InvalidOperationException("A positive candle interval is required.")
        self.GetWorkingSecurities()
        lines = [str(line).strip() for line in File.ReadLines(self.RatioHistoryFile) if str(line).strip()]
        if len(lines) < 2 or lines[0] != "Time,LongShortRatio":
            raise InvalidOperationException("Expected Time,LongShortRatio and at least one published observation.")
        records = []
        for line in lines[1:]:
            fields = line.split(",")
            if len(fields) != 2:
                raise InvalidOperationException("Expected two CSV fields.")
            published = DateTime.Parse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            ratio = Decimal.Parse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture)
            if ratio <= 0 or records and published <= records[-1][0]:
                raise InvalidOperationException("Ratios must be positive and publication times strictly increasing UTC timestamps.")
            records.append((published, ratio))
        self._observations = records
        super(bitcoin_leverage_sentiment_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        available_at = candle.OpenTime.Add(self.CandleType.Arg)
        previous = self._last_z
        changed = False
        while self._cursor < len(self._observations) and self._observations[self._cursor][0] <= available_at:
            self._ratios.append(self._observations[self._cursor][1])
            self._cursor += 1
            if len(self._ratios) > self.ZLength:
                self._ratios.pop(0)
            self._last_z = None
            if len(self._ratios) == self.ZLength:
                mean = sum(self._ratios, Decimal.Zero) / Decimal(self.ZLength)
                variance = sum(((value - mean) * (value - mean) for value in self._ratios), Decimal.Zero) / Decimal(self.ZLength)
                deviation = Convert.ToDecimal(Math.Sqrt(float(variance)))
                if deviation > 0:
                    self._last_z = (self._ratios[-1] - mean) / deviation
            changed = True
        if not changed or previous is None or self._last_z is None or not self.IsFormedAndOnlineAndAllowTrading():
            return
        if self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        z = self._last_z
        target = None
        if previous <= self.LongEntry and z > self.LongEntry:
            target = self.Volume if self.TradeDirection is None or self.TradeDirection == Sides.Buy else Decimal.Zero
        elif previous >= self.ShortEntry and z < self.ShortEntry:
            target = -self.Volume if self.TradeDirection is None or self.TradeDirection == Sides.Sell else Decimal.Zero
        elif (self.Position > 0 and previous >= self.LongExit and z < self.LongExit) or (self.Position < 0 and previous <= self.ShortExit and z > self.ShortExit):
            target = Decimal.Zero
        if target is not None:
            change = target - self.Position
            if change > 0:
                self.BuyMarket(change)
            elif change < 0:
                self.SellMarket(-change)

    def CreateClone(self):
        return bitcoin_leverage_sentiment_strategy()
