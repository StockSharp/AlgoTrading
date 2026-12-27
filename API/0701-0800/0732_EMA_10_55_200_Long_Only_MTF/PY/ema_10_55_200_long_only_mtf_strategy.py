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

class ema_10_55_200_long_only_mtf_strategy(Strategy):
    """EMA 10 55 200 Long Only MTF trading rules."""

    def __init__(self):
        super(ema_10_55_200_long_only_mtf_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(4))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["EmaLength1"] = self.Param("EmaLength1", 10).SetDisplay("EmaLength1", "EmaLength1 calculation length.", "Parameters")
        self._settings["EmaLength2"] = self.Param("EmaLength2", 55).SetDisplay("EmaLength2", "EmaLength2 calculation length.", "Parameters")
        self._settings["EmaLength3"] = self.Param("EmaLength3", 200).SetDisplay("EmaLength3", "EmaLength3 calculation length.", "Parameters")
        self._settings["EmaLength4"] = self.Param("EmaLength4", 500).SetDisplay("EmaLength4", "EmaLength4 calculation length.", "Parameters")
        self._settings["DailyCandleType"] = self.Param("DailyCandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("DailyCandleType", "Completed daily trend candles.", "Parameters")
        self._settings["WeeklyCandleType"] = self.Param("WeeklyCandleType", DataType.TimeFrame(TimeSpan.FromDays(7))).SetDisplay("WeeklyCandleType", "Completed weekly trend candles.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("5", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "StopLossPercent threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous12 = self._previous23 = self._previous14 = self._previous13 = None
        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill
        self._higher_buckets = {}; self._higher_values = {}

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
    def EmaLength4(self):
        return self._settings["EmaLength4"].Value

    @EmaLength4.setter
    def EmaLength4(self, value):
        self._settings["EmaLength4"].Value = value

    @property
    def DailyCandleType(self):
        return self._settings["DailyCandleType"].Value

    @DailyCandleType.setter
    def DailyCandleType(self, value):
        self._settings["DailyCandleType"].Value = value

    @property
    def WeeklyCandleType(self):
        return self._settings["WeeklyCandleType"].Value

    @WeeklyCandleType.setter
    def WeeklyCandleType(self, value):
        self._settings["WeeklyCandleType"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_10_55_200_long_only_mtf_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous12 = self._previous23 = self._previous14 = self._previous13 = None
        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self._higher_buckets = {}; self._higher_values = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.EmaLength1, self.EmaLength2, self.EmaLength3, self.EmaLength4) < 1 or self.StopLossPercent <= 0 or not self._is_frame_valid(self.DailyCandleType) or not self._is_frame_valid(self.WeeklyCandleType):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_10_55_200_long_only_mtf_strategy, self).OnStarted2(time)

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
        a = self._ema("a", self.EmaLength1, candle.ClosePrice, candle.OpenTime); b = self._ema("b", self.EmaLength2, candle.ClosePrice, candle.OpenTime); c = self._ema("c", self.EmaLength3, candle.ClosePrice, candle.OpenTime); d = self._ema("d", self.EmaLength4, candle.ClosePrice, candle.OpenTime)
        daily_fast = self._higher("dailyFast", self.DailyCandleType.Arg, self.EmaLength2, candle, True); daily_slow = self._higher("dailySlow", self.DailyCandleType.Arg, self.EmaLength3, candle, True)
        weekly_fast = self._higher("weeklyFast", self.WeeklyCandleType.Arg, self.EmaLength2, candle, True); weekly_slow = self._higher("weeklySlow", self.WeeklyCandleType.Arg, self.EmaLength3, candle, True)
        if any(v is None for v in (a, b, c, d)): return
        cross12 = self._previous12 is not None and self._previous12 <= 0 and a > b; cross23 = self._previous23 is not None and self._previous23 <= 0 and b > c; cross14 = self._previous14 is not None and self._previous14 <= 0 and a > d
        exit_signal = self._previous13 is not None and self._previous13 >= 0 and a < c or self._previous14 is not None and self._previous14 >= 0 and a < d
        self._previous12 = a - b; self._previous23 = b - c; self._previous14 = a - d; self._previous13 = a - c
        if not self._can_trade(): return
        if self.Position > 0 and (exit_signal or self._risk(candle.ClosePrice, self._entry_price * self.StopLossPercent / Decimal(100), Decimal(0), Decimal(0))): self._move_to(Decimal(0))
        elif self.Position == 0 and all(v is not None for v in (daily_fast, daily_slow, weekly_fast, weekly_slow)) and daily_fast > daily_slow and weekly_fast > weekly_slow and (cross12 and candle.HighPrice > b or cross23 or cross14): self._move_to(self.Volume)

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
            if self._price_area is not None and key in ("a", "b", "c", "d"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _track_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position): self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position): self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        if current != 0 and (Math.Sign(current) != Math.Sign(self._filled_position) or Math.Abs(current) > Math.Abs(self._filled_position)): self._best_price = self._entry_price
        self._filled_position = current

    def _risk(self, price, stop_distance, profit_distance, trailing_distance):
        if self.Position == 0: return False
        direction = Math.Sign(self.Position)
        self._best_price = max(self._best_price, price) if direction > 0 else min(self._best_price, price)
        return (stop_distance > 0 and (price - self._entry_price) * direction <= -stop_distance or profit_distance > 0 and (price - self._entry_price) * direction >= profit_distance or trailing_distance > 0 and (self._best_price - price) * direction >= trailing_distance)

    def _higher(self, key, frame, length, candle, is_ema):
        basis = self.CandleType.Arg; bucket = DateTime(candle.OpenTime.Ticks // frame.Ticks * frame.Ticks, DateTimeKind.Utc)
        old = self._higher_buckets.get(key); count = old[1] + 1 if old is not None and old[0] == bucket else 1 if candle.OpenTime == bucket else 0
        self._higher_buckets[key] = (bucket, count)
        if candle.OpenTime + basis == bucket + frame and count == frame.Ticks // basis.Ticks:
            self._higher_values[key] = self._ema("higher:" + key, length, candle.ClosePrice, candle.OpenTime) if is_ema else self._mean("higher:" + key, length, candle.ClosePrice)
        return self._higher_values.get(key)

    def _is_frame_valid(self, value):
        return value is not None and isinstance(value.Arg, TimeSpan) and value.Arg >= self.CandleType.Arg and value.Arg.Ticks % self.CandleType.Arg.Ticks == 0

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def CreateClone(self):
        return ema_10_55_200_long_only_mtf_strategy()
