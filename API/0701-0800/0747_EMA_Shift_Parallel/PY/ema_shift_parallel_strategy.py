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

class ema_shift_parallel_strategy(Strategy):
    """EMA Shift Parallel trading rules."""

    def __init__(self):
        super(ema_shift_parallel_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["IsLongEnabled"] = self.Param("IsLongEnabled", True).SetDisplay("IsLongEnabled", "IsLongEnabled switch.", "Parameters")
        self._settings["IsShortEnabled"] = self.Param("IsShortEnabled", True).SetDisplay("IsShortEnabled", "IsShortEnabled switch.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 10).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 30).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._settings["LongShiftPercent"] = self.Param("LongShiftPercent", Decimal.Parse("0.1", CultureInfo.InvariantCulture)).SetDisplay("LongShiftPercent", "LongShiftPercent threshold.", "Parameters")
        self._settings["ShortShiftPercent"] = self.Param("ShortShiftPercent", Decimal.Parse("0.1", CultureInfo.InvariantCulture)).SetDisplay("ShortShiftPercent", "ShortShiftPercent threshold.", "Parameters")
        self._settings["LongStopPercent"] = self.Param("LongStopPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("LongStopPercent", "LongStopPercent threshold.", "Parameters")
        self._settings["ShortStopPercent"] = self.Param("ShortStopPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("ShortStopPercent", "ShortStopPercent threshold.", "Parameters")
        self._settings["LongTrailingActivationPercent"] = self.Param("LongTrailingActivationPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("LongTrailingActivationPercent", "LongTrailingActivationPercent threshold.", "Parameters")
        self._settings["ShortTrailingActivationPercent"] = self.Param("ShortTrailingActivationPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("ShortTrailingActivationPercent", "ShortTrailingActivationPercent threshold.", "Parameters")
        self._settings["LongTrailingOffsetPercent"] = self.Param("LongTrailingOffsetPercent", Decimal.Parse("0.5", CultureInfo.InvariantCulture)).SetDisplay("LongTrailingOffsetPercent", "LongTrailingOffsetPercent threshold.", "Parameters")
        self._settings["ShortTrailingOffsetPercent"] = self.Param("ShortTrailingOffsetPercent", Decimal.Parse("0.5", CultureInfo.InvariantCulture)).SetDisplay("ShortTrailingOffsetPercent", "ShortTrailingOffsetPercent threshold.", "Parameters")
        self._settings["IsCloseSignalEnabled"] = self.Param("IsCloseSignalEnabled", True).SetDisplay("IsCloseSignalEnabled", "IsCloseSignalEnabled switch.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_long = self._previous_short = None
        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def IsLongEnabled(self):
        return self._settings["IsLongEnabled"].Value

    @IsLongEnabled.setter
    def IsLongEnabled(self, value):
        self._settings["IsLongEnabled"].Value = value

    @property
    def IsShortEnabled(self):
        return self._settings["IsShortEnabled"].Value

    @IsShortEnabled.setter
    def IsShortEnabled(self, value):
        self._settings["IsShortEnabled"].Value = value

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
    def LongShiftPercent(self):
        return self._settings["LongShiftPercent"].Value

    @LongShiftPercent.setter
    def LongShiftPercent(self, value):
        self._settings["LongShiftPercent"].Value = value

    @property
    def ShortShiftPercent(self):
        return self._settings["ShortShiftPercent"].Value

    @ShortShiftPercent.setter
    def ShortShiftPercent(self, value):
        self._settings["ShortShiftPercent"].Value = value

    @property
    def LongStopPercent(self):
        return self._settings["LongStopPercent"].Value

    @LongStopPercent.setter
    def LongStopPercent(self, value):
        self._settings["LongStopPercent"].Value = value

    @property
    def ShortStopPercent(self):
        return self._settings["ShortStopPercent"].Value

    @ShortStopPercent.setter
    def ShortStopPercent(self, value):
        self._settings["ShortStopPercent"].Value = value

    @property
    def LongTrailingActivationPercent(self):
        return self._settings["LongTrailingActivationPercent"].Value

    @LongTrailingActivationPercent.setter
    def LongTrailingActivationPercent(self, value):
        self._settings["LongTrailingActivationPercent"].Value = value

    @property
    def ShortTrailingActivationPercent(self):
        return self._settings["ShortTrailingActivationPercent"].Value

    @ShortTrailingActivationPercent.setter
    def ShortTrailingActivationPercent(self, value):
        self._settings["ShortTrailingActivationPercent"].Value = value

    @property
    def LongTrailingOffsetPercent(self):
        return self._settings["LongTrailingOffsetPercent"].Value

    @LongTrailingOffsetPercent.setter
    def LongTrailingOffsetPercent(self, value):
        self._settings["LongTrailingOffsetPercent"].Value = value

    @property
    def ShortTrailingOffsetPercent(self):
        return self._settings["ShortTrailingOffsetPercent"].Value

    @ShortTrailingOffsetPercent.setter
    def ShortTrailingOffsetPercent(self, value):
        self._settings["ShortTrailingOffsetPercent"].Value = value

    @property
    def IsCloseSignalEnabled(self):
        return self._settings["IsCloseSignalEnabled"].Value

    @IsCloseSignalEnabled.setter
    def IsCloseSignalEnabled(self, value):
        self._settings["IsCloseSignalEnabled"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_shift_parallel_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_long = self._previous_short = None
        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.SlowEmaLength) < 1 or not 0 <= self.LongShiftPercent < 100 or self.ShortShiftPercent < 0 or min(self.LongStopPercent, self.ShortStopPercent, self.LongTrailingOffsetPercent, self.ShortTrailingOffsetPercent) <= 0 or min(self.LongTrailingActivationPercent, self.ShortTrailingActivationPercent) < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_shift_parallel_strategy, self).OnStarted2(time)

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
        if fast is None or slow is None: return
        long_diff = fast * (Decimal(1) - self.LongShiftPercent / Decimal(100)) - slow; short_diff = fast * (Decimal(1) + self.ShortShiftPercent / Decimal(100)) - slow
        before_long = self._previous_long; before_short = self._previous_short; self._previous_long = long_diff; self._previous_short = short_diff
        if not self._can_trade(): return
        self._risk(candle.ClosePrice, Decimal(0), Decimal(0), Decimal(0))
        activation = self.LongTrailingActivationPercent if self.Position > 0 else self.ShortTrailingActivationPercent; offset = self.LongTrailingOffsetPercent if self.Position > 0 else self.ShortTrailingOffsetPercent
        trail = self._entry_price * offset / Decimal(100) if self.Position != 0 and (self._best_price - self._entry_price) * Math.Sign(self.Position) >= self._entry_price * activation / Decimal(100) else Decimal(0)
        close_signal = self.IsCloseSignalEnabled and (self.Position > 0 and before_long is not None and before_long >= 0 and long_diff < 0 or self.Position < 0 and before_short is not None and before_short <= 0 and short_diff > 0)
        if self.Position != 0 and (self._risk(candle.ClosePrice, self._entry_price * (self.LongStopPercent if self.Position > 0 else self.ShortStopPercent) / Decimal(100), Decimal(0), trail) or close_signal): self._move_to(Decimal(0))
        elif self.IsLongEnabled and before_long is not None and before_long <= 0 and long_diff > 0 and self.Position <= 0: self._move_to(self.Volume)
        elif self.IsShortEnabled and before_short is not None and before_short >= 0 and short_diff < 0 and self.Position >= 0: self._move_to(-self.Volume)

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

    def CreateClone(self):
        return ema_shift_parallel_strategy()
