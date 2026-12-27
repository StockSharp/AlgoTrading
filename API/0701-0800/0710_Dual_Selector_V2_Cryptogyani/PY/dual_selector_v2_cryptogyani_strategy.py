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
from StockSharp.Algo.Indicators import AverageTrueRange, ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class dual_selector_v2_cryptogyani_strategy(Strategy):
    """Dual Selector V2 Cryptogyani trading rules."""

    def __init__(self):
        super(dual_selector_v2_cryptogyani_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["StrategySelector"] = self.Param("StrategySelector", 1).SetDisplay("StrategySelector", "StrategySelector calculation length.", "Parameters")
        self._settings["FastLength"] = self.Param("FastLength", 10).SetDisplay("FastLength", "FastLength calculation length.", "Parameters")
        self._settings["SlowLength"] = self.Param("SlowLength", 30).SetDisplay("SlowLength", "SlowLength calculation length.", "Parameters")
        self._settings["HtfCandleType"] = self.Param("HtfCandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("HtfCandleType", "Completed higher timeframe candles.", "Parameters")
        self._settings["HtfMaLength"] = self.Param("HtfMaLength", 20).SetDisplay("HtfMaLength", "HtfMaLength calculation length.", "Parameters")
        self._settings["IsTrailingProfitEnabled"] = self.Param("IsTrailingProfitEnabled", False).SetDisplay("IsTrailingProfitEnabled", "IsTrailingProfitEnabled switch.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["TrailingProfitPercent"] = self.Param("TrailingProfitPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("TrailingProfitPercent", "TrailingProfitPercent threshold.", "Parameters")
        self._settings["PartialProfitPercent"] = self.Param("PartialProfitPercent", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("PartialProfitPercent", "PartialProfitPercent threshold.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = None; self._partial_taken = False; self._partial_position = Decimal(0)
        self.OwnTradeReceived += self._track_partial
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
    def StrategySelector(self):
        return self._settings["StrategySelector"].Value

    @StrategySelector.setter
    def StrategySelector(self, value):
        self._settings["StrategySelector"].Value = value

    @property
    def FastLength(self):
        return self._settings["FastLength"].Value

    @FastLength.setter
    def FastLength(self, value):
        self._settings["FastLength"].Value = value

    @property
    def SlowLength(self):
        return self._settings["SlowLength"].Value

    @SlowLength.setter
    def SlowLength(self, value):
        self._settings["SlowLength"].Value = value

    @property
    def HtfCandleType(self):
        return self._settings["HtfCandleType"].Value

    @HtfCandleType.setter
    def HtfCandleType(self, value):
        self._settings["HtfCandleType"].Value = value

    @property
    def HtfMaLength(self):
        return self._settings["HtfMaLength"].Value

    @HtfMaLength.setter
    def HtfMaLength(self, value):
        self._settings["HtfMaLength"].Value = value

    @property
    def IsTrailingProfitEnabled(self):
        return self._settings["IsTrailingProfitEnabled"].Value

    @IsTrailingProfitEnabled.setter
    def IsTrailingProfitEnabled(self, value):
        self._settings["IsTrailingProfitEnabled"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    @property
    def TrailingProfitPercent(self):
        return self._settings["TrailingProfitPercent"].Value

    @TrailingProfitPercent.setter
    def TrailingProfitPercent(self, value):
        self._settings["TrailingProfitPercent"].Value = value

    @property
    def PartialProfitPercent(self):
        return self._settings["PartialProfitPercent"].Value

    @PartialProfitPercent.setter
    def PartialProfitPercent(self, value):
        self._settings["PartialProfitPercent"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def StopAtrMultiplier(self):
        return self._settings["StopAtrMultiplier"].Value

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._settings["StopAtrMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dual_selector_v2_cryptogyani_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = None; self._partial_taken = False; self._partial_position = Decimal(0)
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self._higher_buckets = {}; self._higher_values = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.StrategySelector not in (1, 2) or min(self.FastLength, self.SlowLength, self.HtfMaLength, self.AtrPeriod) < 1 or not self._is_frame_valid(self.HtfCandleType) or min(self.TakeProfitPercent, self.TrailingProfitPercent, self.StopAtrMultiplier) <= 0 or not 0 < self.PartialProfitPercent < 100:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dual_selector_v2_cryptogyani_strategy, self).OnStarted2(time)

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
        fast = self._mean("fast", self.FastLength, candle.ClosePrice); slow = self._mean("slow", self.SlowLength, candle.ClosePrice); higher = self._higher("trend", self.HtfCandleType.Arg, self.HtfMaLength, candle, False); atr = self._atr("atr", self.AtrPeriod, candle)
        if fast is None or slow is None: return
        before = self._previous_difference; self._previous_difference = fast - slow
        if not self._can_trade(): return
        if self.Position > 0:
            self._risk(candle.ClosePrice, Decimal(0), Decimal(0), Decimal(0))
            if self.StrategySelector == 1:
                reached = candle.ClosePrice >= self._entry_price * (Decimal(1) + self.TakeProfitPercent / Decimal(100))
                if not self.IsTrailingProfitEnabled and reached or self.IsTrailingProfitEnabled and self._best_price >= self._entry_price * (Decimal(1) + self.TakeProfitPercent / Decimal(100)) and candle.ClosePrice <= self._best_price * (Decimal(1) - self.TrailingProfitPercent / Decimal(100)): self._move_to(Decimal(0))
            elif atr is not None and atr > 0 and self._risk(candle.ClosePrice, atr * self.StopAtrMultiplier, Decimal(0), Decimal(0)): self._move_to(Decimal(0))
            elif not self._partial_taken and candle.ClosePrice >= self._entry_price * (Decimal(1) + self.TakeProfitPercent / Decimal(100)):
                step = self.Security.VolumeStep or Decimal.Parse("0.001", CultureInfo.InvariantCulture); remaining = Math.Floor(self.Position * (Decimal(1) - self.PartialProfitPercent / Decimal(100)) / step) * step
                if remaining >= (self.Security.MinVolume or step) and remaining < self.Position: self._move_to(remaining)
            return
        if before is not None and before <= 0 and fast > slow and (self.StrategySelector == 1 or higher is not None and candle.ClosePrice > higher): self._move_to(self.Volume)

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
    def _track_partial(self, subscription, trade):
        if self.Position == 0: self._partial_taken = False
        elif self.Position < self._partial_position: self._partial_taken = True
        self._partial_position = self.Position

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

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

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def CreateClone(self):
        return dual_selector_v2_cryptogyani_strategy()
