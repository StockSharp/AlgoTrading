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

class aurora_divergence_strategy(Strategy):
    """Aurora Divergence trading rules."""

    def __init__(self):
        super(aurora_divergence_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Lookback"] = self.Param("Lookback", 20).SetDisplay("Lookback", "Lookback calculation length.", "Parameters")
        self._settings["ZLength"] = self.Param("ZLength", 20).SetDisplay("ZLength", "ZLength calculation length.", "Parameters")
        self._settings["ZThreshold"] = self.Param("ZThreshold", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("ZThreshold", "ZThreshold threshold.", "Parameters")
        self._settings["UseZFilter"] = self.Param("UseZFilter", False).SetDisplay("UseZFilter", "UseZFilter switch.", "Parameters")
        self._settings["HtfCandleType"] = self.Param("HtfCandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("HtfCandleType", "Completed higher timeframe trend candles.", "Parameters")
        self._settings["HtfMaLength"] = self.Param("HtfMaLength", 20).SetDisplay("HtfMaLength", "HtfMaLength calculation length.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "AtrLength calculation length.", "Parameters")
        self._settings["AtrThreshold"] = self.Param("AtrThreshold", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("AtrThreshold", "AtrThreshold threshold.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._settings["ProfitAtrMultiplier"] = self.Param("ProfitAtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("ProfitAtrMultiplier", "ProfitAtrMultiplier threshold.", "Parameters")
        self._settings["MaxBarsInTrade"] = self.Param("MaxBarsInTrade", 50).SetDisplay("MaxBarsInTrade", "MaxBarsInTrade calculation length.", "Parameters")
        self._settings["CooldownBars"] = self.Param("CooldownBars", 5).SetDisplay("CooldownBars", "CooldownBars calculation length.", "Parameters")
        self._settings["IsHtfFilterEnabled"] = self.Param("IsHtfFilterEnabled", True).SetDisplay("IsHtfFilterEnabled", "Require completed higher timeframe trend confirmation.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_close = None; self._obv = self._time_position = Decimal(0); self._bars_held = self._cooldown = 0
        self.OwnTradeReceived += self._trade_clock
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
    def Lookback(self):
        return self._settings["Lookback"].Value

    @Lookback.setter
    def Lookback(self, value):
        self._settings["Lookback"].Value = value

    @property
    def ZLength(self):
        return self._settings["ZLength"].Value

    @ZLength.setter
    def ZLength(self, value):
        self._settings["ZLength"].Value = value

    @property
    def ZThreshold(self):
        return self._settings["ZThreshold"].Value

    @ZThreshold.setter
    def ZThreshold(self, value):
        self._settings["ZThreshold"].Value = value

    @property
    def IsZFilterUsed(self):
        return self._settings["UseZFilter"].Value

    @IsZFilterUsed.setter
    def IsZFilterUsed(self, value):
        self._settings["UseZFilter"].Value = value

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
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AtrThreshold(self):
        return self._settings["AtrThreshold"].Value

    @AtrThreshold.setter
    def AtrThreshold(self, value):
        self._settings["AtrThreshold"].Value = value

    @property
    def StopAtrMultiplier(self):
        return self._settings["StopAtrMultiplier"].Value

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._settings["StopAtrMultiplier"].Value = value

    @property
    def ProfitAtrMultiplier(self):
        return self._settings["ProfitAtrMultiplier"].Value

    @ProfitAtrMultiplier.setter
    def ProfitAtrMultiplier(self, value):
        self._settings["ProfitAtrMultiplier"].Value = value

    @property
    def MaxBarsInTrade(self):
        return self._settings["MaxBarsInTrade"].Value

    @MaxBarsInTrade.setter
    def MaxBarsInTrade(self, value):
        self._settings["MaxBarsInTrade"].Value = value

    @property
    def CooldownBars(self):
        return self._settings["CooldownBars"].Value

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._settings["CooldownBars"].Value = value

    def _remember_order(self, order):
        self._pending = order

    @property
    def IsHtfFilterEnabled(self):
        return self._settings["IsHtfFilterEnabled"].Value

    @IsHtfFilterEnabled.setter
    def IsHtfFilterEnabled(self, value):
        self._settings["IsHtfFilterEnabled"].Value = value

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(aurora_divergence_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_close = None; self._obv = self._time_position = Decimal(0); self._bars_held = self._cooldown = 0
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self._higher_buckets = {}; self._higher_values = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.Lookback, self.ZLength) < 2 or self.ZThreshold < 0 or self.IsHtfFilterEnabled and not self._is_frame_valid(self.HtfCandleType) or min(self.HtfMaLength, self.AtrLength, self.MaxBarsInTrade) < 1 or self.AtrThreshold < 0 or min(self.StopAtrMultiplier, self.ProfitAtrMultiplier) <= 0 or self.CooldownBars < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(aurora_divergence_strategy, self).OnStarted2(time)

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
        if self._previous_close is not None: self._obv += Math.Sign(candle.ClosePrice - self._previous_close) * candle.TotalVolume
        self._previous_close = candle.ClosePrice; prices = self._window("price", candle.ClosePrice, self.Lookback); volumes = self._window("obv", self._obv, self.Lookback); z = self._window("z", candle.ClosePrice, self.ZLength)
        trend = self._higher("trend", self.HtfCandleType.Arg, self.HtfMaLength, candle, False) if self.IsHtfFilterEnabled else None; atr = self._atr("atr", self.AtrLength, candle)
        if self.Position != 0: self._bars_held += 1
        elif self._cooldown > 0: self._cooldown -= 1
        if not self._can_trade(): return
        if self.Position != 0 and (atr is not None and atr > 0 and self._risk(candle.ClosePrice, atr * self.StopAtrMultiplier, atr * self.ProfitAtrMultiplier, Decimal(0)) or self._bars_held >= self.MaxBarsInTrade): self._move_to(Decimal(0)); return
        if len(prices) < self.Lookback or len(z) < self.ZLength or self.IsHtfFilterEnabled and trend is None or atr is None or atr <= self.AtrThreshold or self._cooldown > 0: return
        price_slope = self._slope(prices); obv_slope = self._slope(volumes); sd = self._sd(z); score = Decimal(0) if sd == 0 else (candle.ClosePrice - sum(z, Decimal(0)) / Decimal(len(z))) / sd
        if price_slope < 0 and obv_slope > 0 and (not self.IsHtfFilterEnabled or candle.ClosePrice > trend) and (not self.IsZFilterUsed or score <= -self.ZThreshold) and self.Position <= 0: self._move_to(self.Volume)
        elif price_slope > 0 and obv_slope < 0 and (not self.IsHtfFilterEnabled or candle.ClosePrice < trend) and (not self.IsZFilterUsed or score >= self.ZThreshold) and self.Position >= 0: self._move_to(-self.Volume)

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
    def _trade_clock(self, subscription, trade):
        if self.Position == 0 and self._time_position != 0: self._cooldown = self.CooldownBars; self._bars_held = 0
        elif Math.Sign(self.Position) != Math.Sign(self._time_position): self._bars_held = 0
        self._time_position = self.Position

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

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    @staticmethod
    def _sd(values):
        mean = sum(values, Decimal(0)) / Decimal(len(values))
        return Convert.ToDecimal(Math.Sqrt(float(sum(((v - mean) * (v - mean) for v in values), Decimal(0)) / Decimal(len(values)))))

    @staticmethod
    def _slope(values):
        n = len(values); center = Decimal(n - 1) / Decimal(2); mean = sum(values, Decimal(0)) / Decimal(n)
        return sum(((Decimal(i) - center) * (v - mean) for i, v in enumerate(values)), Decimal(0)) / (Decimal(n) * Decimal(n * n - 1) / Decimal(12))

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

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def CreateClone(self):
        return aurora_divergence_strategy()
