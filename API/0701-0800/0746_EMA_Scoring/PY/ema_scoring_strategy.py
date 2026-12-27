import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ema_scoring_strategy(Strategy):
    """EMA Scoring trading rules."""

    def __init__(self):
        super(ema_scoring_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["EmaLength1"] = self.Param("EmaLength1", 21).SetDisplay("EmaLength1", "EmaLength1 calculation length.", "Parameters")
        self._settings["EmaLength2"] = self.Param("EmaLength2", 50).SetDisplay("EmaLength2", "EmaLength2 calculation length.", "Parameters")
        self._settings["EmaLength3"] = self.Param("EmaLength3", 100).SetDisplay("EmaLength3", "EmaLength3 calculation length.", "Parameters")
        self._settings["ScoreThreshold"] = self.Param("ScoreThreshold", 4).SetDisplay("ScoreThreshold", "ScoreThreshold calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous1 = self._previous2 = self._previous3 = self._previous_score = None
        self._price_area = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def EmaLength1(self):
        return self._settings["EmaLength1"].Value

    @EmaLength1.setter
    def EmaLength1(self, value):
        self._settings["EmaLength1"].Value = value

    @property
    def EmaLength2(self):
        return self._settings["EmaLength2"].Value

    @EmaLength2.setter
    def EmaLength2(self, value):
        self._settings["EmaLength2"].Value = value

    @property
    def EmaLength3(self):
        return self._settings["EmaLength3"].Value

    @EmaLength3.setter
    def EmaLength3(self, value):
        self._settings["EmaLength3"].Value = value

    @property
    def ScoreThreshold(self):
        return self._settings["ScoreThreshold"].Value

    @ScoreThreshold.setter
    def ScoreThreshold(self, value):
        self._settings["ScoreThreshold"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_scoring_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous1 = self._previous2 = self._previous3 = self._previous_score = None
        self._price_area = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.EmaLength1, self.EmaLength2, self.EmaLength3) < 1 or not 1 <= self.ScoreThreshold <= 6:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_scoring_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self._price_area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        a = self._ema("first", self.EmaLength1, candle.ClosePrice, candle.OpenTime); b = self._ema("second", self.EmaLength2, candle.ClosePrice, candle.OpenTime); c = self._ema("third", self.EmaLength3, candle.ClosePrice, candle.OpenTime)
        if any(v is None for v in (a, b, c)): return
        score = None if self._previous1 is None else Math.Sign(a - b) + Math.Sign(a - c) + Math.Sign(b - c) + Math.Sign(a - self._previous1) + Math.Sign(b - self._previous2) + Math.Sign(c - self._previous3)
        before = self._previous_score; self._previous1 = a; self._previous2 = b; self._previous3 = c; self._previous_score = score
        if not self._can_trade() or before is None or score is None: return
        if before < self.ScoreThreshold and score >= self.ScoreThreshold and self.Position <= 0: self._move_to(self.Volume)
        elif before > -self.ScoreThreshold and score <= -self.ScoreThreshold and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed and not result.IsEmpty else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("first", "second", "third"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def CreateClone(self):
        return ema_scoring_strategy()
