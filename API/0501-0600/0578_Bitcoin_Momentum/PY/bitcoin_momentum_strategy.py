import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import AverageTrueRange, ExponentialMovingAverage, CandleIndicatorValue, DecimalIndicatorValue

class bitcoin_momentum_strategy(Strategy):
    """Long-only momentum above a completed higher-timeframe EMA with a nonloosening prior-bar ATR trail."""

    def __init__(self):
        super(bitcoin_momentum_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished base interval used for price, ATR and higher-period completion.", "Parameters")
        self._settings["HigherCandleType"] = self.Param("HigherCandleType", DataType.TimeFrame(TimeSpan.FromDays(7))).SetDisplay("HigherCandleType", "Integral higher interval, aligned to complete UTC buckets.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 20).SetDisplay("EmaLength", "EMA length in fully completed higher-timeframe closes.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 5).SetDisplay("AtrLength", "Wilder ATR length on completed base candles.", "Parameters")
        self._settings["TrailStopLookback"] = self.Param("TrailStopLookback", 7).SetDisplay("TrailStopLookback", "Base-candle high window for the trailing level.", "Parameters")
        self._settings["TrailStopMultiplier"] = self.Param("TrailStopMultiplier", Decimal.Parse("0.2")).SetDisplay("TrailStopMultiplier", "Positive ATR distance below the highest base-candle high.", "Parameters")
        self._settings["StartTime"] = self.Param("StartTime", DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("StartTime", "Inclusive UTC entry start.", "Parameters")
        self._settings["EndTime"] = self.Param("EndTime", DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("EndTime", "Inclusive UTC entry end; open exposure is closed on the next completed candle.", "Parameters")
        self._atr = self._higher_ema = None
        self._highs = []
        self._last_time = DateTime.MinValue
        self._higher_bucket = None
        self._higher_count = 0
        self._higher_value = self._previous_atr = self._trailing_stop = None
        self._pending = None
        self.OrderRegistering += self._remember_order

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def HigherCandleType(self):
        return self._settings["HigherCandleType"].Value

    @HigherCandleType.setter
    def HigherCandleType(self, value):
        self._settings["HigherCandleType"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def TrailStopLookback(self):
        return self._settings["TrailStopLookback"].Value

    @TrailStopLookback.setter
    def TrailStopLookback(self, value):
        self._settings["TrailStopLookback"].Value = value

    @property
    def TrailStopMultiplier(self):
        return self._settings["TrailStopMultiplier"].Value

    @TrailStopMultiplier.setter
    def TrailStopMultiplier(self, value):
        self._settings["TrailStopMultiplier"].Value = value

    @property
    def StartTime(self):
        return self._settings["StartTime"].Value

    @StartTime.setter
    def StartTime(self, value):
        self._settings["StartTime"].Value = value

    @property
    def EndTime(self):
        return self._settings["EndTime"].Value

    @EndTime.setter
    def EndTime(self, value):
        self._settings["EndTime"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bitcoin_momentum_strategy, self).OnReseted()
        self._atr = self._higher_ema = None
        self._highs = []
        self._last_time = DateTime.MinValue
        self._higher_bucket = None
        self._higher_count = 0
        self._higher_value = self._previous_atr = self._trailing_stop = None
        self._pending = None

    def OnStarted2(self, time):
        frame, higher = self.CandleType.Arg, self.HigherCandleType.Arg
        if self.EmaLength <= 0 or self.AtrLength <= 0 or self.TrailStopLookback <= 0 or self.TrailStopMultiplier <= 0:
            raise InvalidOperationException("Positive EMA, ATR and trailing periods and distance are required.")
        if not isinstance(frame, TimeSpan) or not isinstance(higher, TimeSpan) or frame <= TimeSpan.Zero or higher <= frame or higher.Ticks % frame.Ticks:
            raise InvalidOperationException("A positive source interval and an integral higher interval are required.")
        if self.EndTime < self.StartTime or self.StartTime.Kind != DateTimeKind.Utc or self.EndTime.Kind != DateTimeKind.Utc:
            raise InvalidOperationException("Ordered UTC entry dates are required.")
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._higher_ema = ExponentialMovingAverage()
        self._higher_ema.Length = self.EmaLength
        super(bitcoin_momentum_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawIndicator(area, self._atr)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        before_atr = self._previous_atr
        value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        self._previous_atr = value.GetValue[Decimal](None) if self._atr.IsFormed else None
        self._highs.append(candle.HighPrice)
        if len(self._highs) > self.TrailStopLookback:
            self._highs.pop(0)
        frame, higher = self.CandleType.Arg, self.HigherCandleType.Arg
        bucket = candle.OpenTime.Ticks // higher.Ticks
        if bucket != self._higher_bucket:
            self._higher_bucket = bucket
            self._higher_count = 0
        self._higher_count += 1
        if self._higher_count == higher.Ticks // frame.Ticks and candle.OpenTime.Add(frame).Ticks % higher.Ticks == 0:
            sample = DecimalIndicatorValue(self._higher_ema, candle.ClosePrice, candle.OpenTime)
            sample.IsFinal = True
            value = self._higher_ema.Process(sample)
            if self._higher_ema.IsFormed:
                self._higher_value = value.GetValue[Decimal](None)
        if self._previous_atr is None or self._higher_value is None or len(self._highs) != self.TrailStopLookback or not self.IsFormedAndOnlineAndAllowTrading():
            return
        if self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        distance, average = self._previous_atr, self._higher_value
        if self.Position != 0:
            if candle.OpenTime > self.EndTime or candle.ClosePrice < average or self._trailing_stop is not None and candle.ClosePrice <= self._trailing_stop:
                self._move_to(Decimal.Zero)
                self._trailing_stop = None
                return
            candidate = max(self._highs) - self.TrailStopMultiplier * distance
            self._trailing_stop = max(self._trailing_stop, candidate) if self._trailing_stop is not None else candidate
            return
        self._trailing_stop = None
        caution = candle.ClosePrice < candle.OpenPrice and before_atr is not None and distance > before_atr
        if self.StartTime <= candle.OpenTime <= self.EndTime and candle.ClosePrice > average and distance > 0 and not caution:
            self._trailing_stop = max(self._highs) - self.TrailStopMultiplier * distance
            self._move_to(self.Volume)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bitcoin_momentum_strategy()
