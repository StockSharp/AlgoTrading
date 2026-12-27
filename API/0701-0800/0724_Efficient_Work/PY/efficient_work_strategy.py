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

class efficient_work_strategy(Strategy):
    """Efficient Work trading rules."""

    def __init__(self):
        super(efficient_work_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["MaPeriod"] = self.Param("MaPeriod", 20).SetDisplay("MaPeriod", "MaPeriod calculation length.", "Parameters")
        self._settings["MediumTfMultiplier"] = self.Param("MediumTfMultiplier", 5).SetDisplay("MediumTfMultiplier", "MediumTfMultiplier calculation length.", "Parameters")
        self._settings["HighTfMultiplier"] = self.Param("HighTfMultiplier", 10).SetDisplay("HighTfMultiplier", "HighTfMultiplier calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._indicators = {}
        self._windows = {}
        self._higher_buckets = {}; self._higher_values = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def MaPeriod(self):
        return self._settings["MaPeriod"].Value

    @MaPeriod.setter
    def MaPeriod(self, value):
        self._settings["MaPeriod"].Value = value

    @property
    def MediumTfMultiplier(self):
        return self._settings["MediumTfMultiplier"].Value

    @MediumTfMultiplier.setter
    def MediumTfMultiplier(self, value):
        self._settings["MediumTfMultiplier"].Value = value

    @property
    def HighTfMultiplier(self):
        return self._settings["HighTfMultiplier"].Value

    @HighTfMultiplier.setter
    def HighTfMultiplier(self, value):
        self._settings["HighTfMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(efficient_work_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._indicators = {}
        self._windows = {}
        self._higher_buckets = {}; self._higher_values = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.MaPeriod < 1 or self.MediumTfMultiplier < 2 or self.HighTfMultiplier <= self.MediumTfMultiplier:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(efficient_work_strategy, self).OnStarted2(time)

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
        basis = self.CandleType.Arg; fast = self._mean("base", self.MaPeriod, candle.ClosePrice)
        medium = self._higher("medium", TimeSpan.FromTicks(basis.Ticks * self.MediumTfMultiplier), self.MaPeriod, candle, False); high = self._higher("high", TimeSpan.FromTicks(basis.Ticks * self.HighTfMultiplier), self.MaPeriod, candle, False)
        if not self._can_trade() or any(v is None for v in (fast, medium, high)): return
        if fast > medium and fast > high and self.Position <= 0: self._move_to(self.Volume)
        elif fast < medium and fast < high and self.Position >= 0: self._move_to(-self.Volume)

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

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _higher(self, key, frame, length, candle, is_ema):
        basis = self.CandleType.Arg; bucket = DateTime(candle.OpenTime.Ticks // frame.Ticks * frame.Ticks, DateTimeKind.Utc)
        old = self._higher_buckets.get(key); count = old[1] + 1 if old is not None and old[0] == bucket else 1 if candle.OpenTime == bucket else 0
        self._higher_buckets[key] = (bucket, count)
        if candle.OpenTime + basis == bucket + frame and count == frame.Ticks // basis.Ticks:
            self._higher_values[key] = self._ema("higher:" + key, length, candle.ClosePrice, candle.OpenTime) if is_ema else self._mean("higher:" + key, length, candle.ClosePrice)
        return self._higher_values.get(key)

    def _is_frame_valid(self, value):
        return value is not None and isinstance(value.Arg, TimeSpan) and value.Arg >= self.CandleType.Arg and value.Arg.Ticks % self.CandleType.Arg.Ticks == 0

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def CreateClone(self):
        return efficient_work_strategy()
