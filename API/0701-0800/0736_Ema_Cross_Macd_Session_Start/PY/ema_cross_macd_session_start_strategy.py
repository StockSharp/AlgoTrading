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

class ema_cross_macd_session_start_strategy(Strategy):
    """Ema Cross Macd Session Start trading rules."""

    def __init__(self):
        super(ema_cross_macd_session_start_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 9).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 21).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._settings["MacdFastPeriod"] = self.Param("MacdFastPeriod", 12).SetDisplay("MacdFastPeriod", "MacdFastPeriod calculation length.", "Parameters")
        self._settings["MacdSlowPeriod"] = self.Param("MacdSlowPeriod", 26).SetDisplay("MacdSlowPeriod", "MacdSlowPeriod calculation length.", "Parameters")
        self._settings["MacdSignalPeriod"] = self.Param("MacdSignalPeriod", 9).SetDisplay("MacdSignalPeriod", "MacdSignalPeriod calculation length.", "Parameters")
        self._settings["SessionStartHour"] = self.Param("SessionStartHour", 9).SetDisplay("SessionStartHour", "SessionStartHour calculation length.", "Parameters")
        self._settings["SessionEndHour"] = self.Param("SessionEndHour", 18).SetDisplay("SessionEndHour", "SessionEndHour calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = None; self._was_in_session = False
        self._price_area = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def SlowEmaLength(self):
        return self._settings["SlowEmaLength"].Value

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._settings["SlowEmaLength"].Value = value

    @property
    def MacdFastPeriod(self):
        return self._settings["MacdFastPeriod"].Value

    @MacdFastPeriod.setter
    def MacdFastPeriod(self, value):
        self._settings["MacdFastPeriod"].Value = value

    @property
    def MacdSlowPeriod(self):
        return self._settings["MacdSlowPeriod"].Value

    @MacdSlowPeriod.setter
    def MacdSlowPeriod(self, value):
        self._settings["MacdSlowPeriod"].Value = value

    @property
    def MacdSignalPeriod(self):
        return self._settings["MacdSignalPeriod"].Value

    @MacdSignalPeriod.setter
    def MacdSignalPeriod(self, value):
        self._settings["MacdSignalPeriod"].Value = value

    @property
    def SessionStartHour(self):
        return self._settings["SessionStartHour"].Value

    @SessionStartHour.setter
    def SessionStartHour(self, value):
        self._settings["SessionStartHour"].Value = value

    @property
    def SessionEndHour(self):
        return self._settings["SessionEndHour"].Value

    @SessionEndHour.setter
    def SessionEndHour(self, value):
        self._settings["SessionEndHour"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_cross_macd_session_start_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = None; self._was_in_session = False
        self._price_area = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.SlowEmaLength, self.MacdFastPeriod, self.MacdSignalPeriod) < 1 or self.MacdSlowPeriod <= self.MacdFastPeriod or not 0 <= self.SessionStartHour <= 23 or not 0 <= self.SessionEndHour <= 24 or self.SessionStartHour == self.SessionEndHour:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_cross_macd_session_start_strategy, self).OnStarted2(time)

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
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime)
        macd_fast = self._ema("macdFast", self.MacdFastPeriod, candle.ClosePrice, candle.OpenTime); macd_slow = self._ema("macdSlow", self.MacdSlowPeriod, candle.ClosePrice, candle.OpenTime)
        signal = self._ema("signal", self.MacdSignalPeriod, macd_fast - macd_slow, candle.OpenTime) if macd_fast is not None and macd_slow is not None else None
        active = self._in_session(candle.OpenTime, self.SessionStartHour, self.SessionEndHour); first = active and not self._was_in_session; self._was_in_session = active
        if fast is None or slow is None or signal is None: return
        difference = fast - slow; before = self._previous_difference; self._previous_difference = difference
        if not self._can_trade(): return
        up = before is not None and before <= 0 and difference > 0; down = before is not None and before >= 0 and difference < 0
        if self.Position != 0 and (not active or self.Position > 0 and down or self.Position < 0 and up): self._move_to(Decimal(0))
        elif active and self.Position <= 0 and (up or first and difference > 0) and macd_fast - macd_slow > signal: self._move_to(self.Volume)
        elif active and self.Position >= 0 and (down or first and difference < 0) and macd_fast - macd_slow < signal: self._move_to(-self.Volume)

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
            if self._price_area is not None and key in ("fast", "slow"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def CreateClone(self):
        return ema_cross_macd_session_start_strategy()
    @staticmethod
    def _in_session(time, start, end):
        return start <= time.Hour < end if start < end else time.Hour >= start or time.Hour < end
