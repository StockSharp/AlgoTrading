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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class dskyz_dafe_matrix_atr_precision_strategy(Strategy):
    """Dskyz DAFE MAtrix ATR Precision trading rules."""

    def __init__(self):
        super(dskyz_dafe_matrix_atr_precision_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastMaType"] = self.Param("FastMaType", "EMA").SetDisplay("FastMaType", "FastMaType selection.", "Parameters")
        self._settings["FastMaLength"] = self.Param("FastMaLength", 9).SetDisplay("FastMaLength", "FastMaLength calculation length.", "Parameters")
        self._settings["SlowMaType"] = self.Param("SlowMaType", "SMA").SetDisplay("SlowMaType", "SlowMaType selection.", "Parameters")
        self._settings["SlowMaLength"] = self.Param("SlowMaLength", 30).SetDisplay("SlowMaLength", "SlowMaLength calculation length.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "AtrMultiplier threshold.", "Parameters")
        self._settings["UseTrendFilter"] = self.Param("UseTrendFilter", True).SetDisplay("UseTrendFilter", "UseTrendFilter switch.", "Parameters")
        self._settings["TrendMaLength"] = self.Param("TrendMaLength", 100).SetDisplay("TrendMaLength", "TrendMaLength calculation length.", "Parameters")
        self._settings["MinimumVolume"] = self.Param("MinimumVolume", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("MinimumVolume", "MinimumVolume threshold.", "Parameters")
        self._settings["VolatilityThreshold"] = self.Param("VolatilityThreshold", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("VolatilityThreshold", "VolatilityThreshold threshold.", "Parameters")
        self._settings["TradingStartHour"] = self.Param("TradingStartHour", 0).SetDisplay("TradingStartHour", "TradingStartHour calculation length.", "Parameters")
        self._settings["TradingEndHour"] = self.Param("TradingEndHour", 24).SetDisplay("TradingEndHour", "TradingEndHour calculation length.", "Parameters")
        self._settings["TrailingStopAtrMultiplier"] = self.Param("TrailingStopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TrailingStopAtrMultiplier", "TrailingStopAtrMultiplier threshold.", "Parameters")
        self._settings["ProfitTargetAtrMultiplier"] = self.Param("ProfitTargetAtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("ProfitTargetAtrMultiplier", "ProfitTargetAtrMultiplier threshold.", "Parameters")
        self._settings["FixedStopAtrMultiplier"] = self.Param("FixedStopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("FixedStopAtrMultiplier", "FixedStopAtrMultiplier threshold.", "Parameters")
        self._settings["TradeQuantity"] = self.Param("TradeQuantity", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("TradeQuantity", "TradeQuantity threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastMaType(self):
        return self._settings["FastMaType"].Value

    @FastMaType.setter
    def FastMaType(self, value):
        self._settings["FastMaType"].Value = value

    @property
    def FastMaLength(self):
        return self._settings["FastMaLength"].Value

    @FastMaLength.setter
    def FastMaLength(self, value):
        self._settings["FastMaLength"].Value = value

    @property
    def SlowMaType(self):
        return self._settings["SlowMaType"].Value

    @SlowMaType.setter
    def SlowMaType(self, value):
        self._settings["SlowMaType"].Value = value

    @property
    def SlowMaLength(self):
        return self._settings["SlowMaLength"].Value

    @SlowMaLength.setter
    def SlowMaLength(self, value):
        self._settings["SlowMaLength"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

    @property
    def IsTrendFilterUsed(self):
        return self._settings["UseTrendFilter"].Value

    @IsTrendFilterUsed.setter
    def IsTrendFilterUsed(self, value):
        self._settings["UseTrendFilter"].Value = value

    @property
    def TrendMaLength(self):
        return self._settings["TrendMaLength"].Value

    @TrendMaLength.setter
    def TrendMaLength(self, value):
        self._settings["TrendMaLength"].Value = value

    @property
    def MinimumVolume(self):
        return self._settings["MinimumVolume"].Value

    @MinimumVolume.setter
    def MinimumVolume(self, value):
        self._settings["MinimumVolume"].Value = value

    @property
    def VolatilityThreshold(self):
        return self._settings["VolatilityThreshold"].Value

    @VolatilityThreshold.setter
    def VolatilityThreshold(self, value):
        self._settings["VolatilityThreshold"].Value = value

    @property
    def TradingStartHour(self):
        return self._settings["TradingStartHour"].Value

    @TradingStartHour.setter
    def TradingStartHour(self, value):
        self._settings["TradingStartHour"].Value = value

    @property
    def TradingEndHour(self):
        return self._settings["TradingEndHour"].Value

    @TradingEndHour.setter
    def TradingEndHour(self, value):
        self._settings["TradingEndHour"].Value = value

    @property
    def TrailingStopAtrMultiplier(self):
        return self._settings["TrailingStopAtrMultiplier"].Value

    @TrailingStopAtrMultiplier.setter
    def TrailingStopAtrMultiplier(self, value):
        self._settings["TrailingStopAtrMultiplier"].Value = value

    @property
    def ProfitTargetAtrMultiplier(self):
        return self._settings["ProfitTargetAtrMultiplier"].Value

    @ProfitTargetAtrMultiplier.setter
    def ProfitTargetAtrMultiplier(self, value):
        self._settings["ProfitTargetAtrMultiplier"].Value = value

    @property
    def FixedStopAtrMultiplier(self):
        return self._settings["FixedStopAtrMultiplier"].Value

    @FixedStopAtrMultiplier.setter
    def FixedStopAtrMultiplier(self, value):
        self._settings["FixedStopAtrMultiplier"].Value = value

    @property
    def TradeQuantity(self):
        return self._settings["TradeQuantity"].Value

    @TradeQuantity.setter
    def TradeQuantity(self, value):
        self._settings["TradeQuantity"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dskyz_dafe_matrix_atr_precision_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.FastMaType not in ("EMA", "SMA", "WMA") or self.SlowMaType not in ("EMA", "SMA", "WMA") or min(self.FastMaLength, self.SlowMaLength, self.AtrPeriod, self.TrendMaLength) < 1 or min(self.AtrMultiplier, self.ProfitTargetAtrMultiplier, self.FixedStopAtrMultiplier, self.TradeQuantity) <= 0 or min(self.MinimumVolume, self.VolatilityThreshold, self.TrailingStopAtrMultiplier) < 0 or not 0 <= self.TradingStartHour <= 23 or not 0 <= self.TradingEndHour <= 24 or self.TradingStartHour == self.TradingEndHour:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dskyz_dafe_matrix_atr_precision_strategy, self).OnStarted2(time)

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
        fast = self._ma("fast", self.FastMaType, self.FastMaLength, candle); slow = self._ma("slow", self.SlowMaType, self.SlowMaLength, candle); trend = self._ema("trend", self.TrendMaLength, candle.ClosePrice, candle.OpenTime); atr = self._atr("atr", self.AtrPeriod, candle)
        if fast is None or slow is None or atr is None or atr <= 0 or self.IsTrendFilterUsed and trend is None or not self._can_trade(): return
        if self._risk(candle.ClosePrice, atr * self.FixedStopAtrMultiplier, atr * self.ProfitTargetAtrMultiplier, atr * self.TrailingStopAtrMultiplier): self._move_to(Decimal(0)); return
        if candle.TotalVolume < self.MinimumVolume or atr * self.AtrMultiplier < self.VolatilityThreshold or not self._in_session(candle.OpenTime, self.TradingStartHour, self.TradingEndHour): return
        if fast > slow and (not self.IsTrendFilterUsed or candle.ClosePrice > trend) and self.Position <= 0: self._move_to(self.TradeQuantity)
        elif fast < slow and (not self.IsTrendFilterUsed or candle.ClosePrice < trend) and self.Position >= 0: self._move_to(-self.TradeQuantity)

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
    def _ma(self, key, kind, length, candle):
        return self._ema(key, length, candle.ClosePrice, candle.OpenTime) if kind == "EMA" else self._wma(key, length, candle.ClosePrice) if kind == "WMA" else self._mean(key, length, candle.ClosePrice)

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key == "trend":
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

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

    def _wma(self, key, length, value):
        values = self._window(key, value, length)
        return sum((v * Decimal(i + 1) for i, v in enumerate(values)), Decimal(0)) / (Decimal(length) * Decimal(length + 1) / Decimal(2)) if len(values) == length else None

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
        return dskyz_dafe_matrix_atr_precision_strategy()
    @staticmethod
    def _in_session(time, start, end):
        return start <= time.Hour < end if start < end else time.Hour >= start or time.Hour < end
