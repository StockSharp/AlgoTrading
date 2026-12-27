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
from StockSharp.Algo.Indicators import AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class double_vegas_super_trend_enhanced_strategy(Strategy):
    """Double Vegas SuperTrend Enhanced trading rules."""

    def __init__(self):
        super(double_vegas_super_trend_enhanced_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["AtrPeriod1"] = self.Param("AtrPeriod1", 10).SetDisplay("AtrPeriod1", "AtrPeriod1 calculation length.", "Parameters")
        self._settings["VegasWindow1"] = self.Param("VegasWindow1", 20).SetDisplay("VegasWindow1", "VegasWindow1 calculation length.", "Parameters")
        self._settings["Multiplier1"] = self.Param("Multiplier1", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("Multiplier1", "Multiplier1 threshold.", "Parameters")
        self._settings["VolatilityAdjustment1"] = self.Param("VolatilityAdjustment1", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("VolatilityAdjustment1", "VolatilityAdjustment1 threshold.", "Parameters")
        self._settings["AtrPeriod2"] = self.Param("AtrPeriod2", 20).SetDisplay("AtrPeriod2", "AtrPeriod2 calculation length.", "Parameters")
        self._settings["VegasWindow2"] = self.Param("VegasWindow2", 40).SetDisplay("VegasWindow2", "VegasWindow2 calculation length.", "Parameters")
        self._settings["Multiplier2"] = self.Param("Multiplier2", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("Multiplier2", "Multiplier2 threshold.", "Parameters")
        self._settings["VolatilityAdjustment2"] = self.Param("VolatilityAdjustment2", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("VolatilityAdjustment2", "VolatilityAdjustment2 threshold.", "Parameters")
        self._settings["TradeDirection"] = self.Param("TradeDirection", "Both").SetDisplay("TradeDirection", "TradeDirection selection.", "Parameters")
        self._settings["UseHoldDays"] = self.Param("UseHoldDays", False).SetDisplay("UseHoldDays", "UseHoldDays switch.", "Parameters")
        self._settings["HoldDays"] = self.Param("HoldDays", 5).SetDisplay("HoldDays", "HoldDays calculation length.", "Parameters")
        self._settings["TPSLCondition"] = self.Param("TPSLCondition", "Both").SetDisplay("TPSLCondition", "TPSLCondition selection.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "StopLossPercent threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._opened = None; self._holding_side = 0
        self.OwnTradeReceived += self._track_open
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill
        self._super_states = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def AtrPeriod1(self):
        return self._settings["AtrPeriod1"].Value

    @AtrPeriod1.setter
    def AtrPeriod1(self, value):
        self._settings["AtrPeriod1"].Value = value

    @property
    def VegasWindow1(self):
        return self._settings["VegasWindow1"].Value

    @VegasWindow1.setter
    def VegasWindow1(self, value):
        self._settings["VegasWindow1"].Value = value

    @property
    def Multiplier1(self):
        return self._settings["Multiplier1"].Value

    @Multiplier1.setter
    def Multiplier1(self, value):
        self._settings["Multiplier1"].Value = value

    @property
    def VolatilityAdjustment1(self):
        return self._settings["VolatilityAdjustment1"].Value

    @VolatilityAdjustment1.setter
    def VolatilityAdjustment1(self, value):
        self._settings["VolatilityAdjustment1"].Value = value

    @property
    def AtrPeriod2(self):
        return self._settings["AtrPeriod2"].Value

    @AtrPeriod2.setter
    def AtrPeriod2(self, value):
        self._settings["AtrPeriod2"].Value = value

    @property
    def VegasWindow2(self):
        return self._settings["VegasWindow2"].Value

    @VegasWindow2.setter
    def VegasWindow2(self, value):
        self._settings["VegasWindow2"].Value = value

    @property
    def Multiplier2(self):
        return self._settings["Multiplier2"].Value

    @Multiplier2.setter
    def Multiplier2(self, value):
        self._settings["Multiplier2"].Value = value

    @property
    def VolatilityAdjustment2(self):
        return self._settings["VolatilityAdjustment2"].Value

    @VolatilityAdjustment2.setter
    def VolatilityAdjustment2(self, value):
        self._settings["VolatilityAdjustment2"].Value = value

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

    @property
    def IsHoldDaysUsed(self):
        return self._settings["UseHoldDays"].Value

    @IsHoldDaysUsed.setter
    def IsHoldDaysUsed(self, value):
        self._settings["UseHoldDays"].Value = value

    @property
    def HoldDays(self):
        return self._settings["HoldDays"].Value

    @HoldDays.setter
    def HoldDays(self, value):
        self._settings["HoldDays"].Value = value

    @property
    def TPSLCondition(self):
        return self._settings["TPSLCondition"].Value

    @TPSLCondition.setter
    def TPSLCondition(self, value):
        self._settings["TPSLCondition"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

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
        super(double_vegas_super_trend_enhanced_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._opened = None; self._holding_side = 0
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self._super_states = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.AtrPeriod1, self.AtrPeriod2) < 1 or min(self.VegasWindow1, self.VegasWindow2) < 2 or min(self.Multiplier1, self.Multiplier2, self.TakeProfitPercent, self.StopLossPercent) <= 0 or min(self.VolatilityAdjustment1, self.VolatilityAdjustment2) < 0 or self.TradeDirection not in ("Both", "Long", "Short") or self.HoldDays < 1 or self.TPSLCondition not in ("Both", "Stop", "Profit", "None"):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(double_vegas_super_trend_enhanced_strategy, self).OnStarted2(time)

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
        v1 = self._window("vegas1", candle.ClosePrice, self.VegasWindow1); v2 = self._window("vegas2", candle.ClosePrice, self.VegasWindow2)
        if len(v1) < self.VegasWindow1 or len(v2) < self.VegasWindow2: return
        mean1 = sum(v1, Decimal(0)) / Decimal(len(v1)); mean2 = sum(v2, Decimal(0)) / Decimal(len(v2))
        if min(mean1, mean2) <= 0: return
        first, up1 = self._flex_super("first", self.AtrPeriod1, self.Multiplier1 * (Decimal(1) + self.VolatilityAdjustment1 * self._sd(v1) / mean1), candle); second, up2 = self._flex_super("second", self.AtrPeriod2, self.Multiplier2 * (Decimal(1) + self.VolatilityAdjustment2 * self._sd(v2) / mean2), candle)
        if first is None or second is None or not self._can_trade(): return
        stop = self._entry_price * self.StopLossPercent / Decimal(100) if self.TPSLCondition in ("Both", "Stop") else Decimal(0); profit = self._entry_price * self.TakeProfitPercent / Decimal(100) if self.TPSLCondition in ("Both", "Profit") else Decimal(0)
        if self.Position != 0 and (self._risk(candle.ClosePrice, stop, profit, Decimal(0)) or self.IsHoldDaysUsed and self._opened is not None and self.CurrentTime - self._opened >= TimeSpan.FromDays(self.HoldDays)): self._move_to(Decimal(0))
        elif up1 and up2 and self.TradeDirection != "Short" and self.Position <= 0: self._move_to(self.Volume)
        elif not up1 and not up2 and self.TradeDirection != "Long" and self.Position >= 0: self._move_to(-self.Volume)
        elif self.Position > 0 and not up1 and not up2 or self.Position < 0 and up1 and up2: self._move_to(Decimal(0))

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _track_open(self, subscription, trade):
        side = Math.Sign(self.Position)
        if side == 0: self._opened = None
        elif side != self._holding_side: self._opened = self.CurrentTime
        self._holding_side = side

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    @staticmethod
    def _sd(values):
        mean = sum(values, Decimal(0)) / Decimal(len(values))
        return Convert.ToDecimal(Math.Sqrt(float(sum(((v - mean) * (v - mean) for v in values), Decimal(0)) / Decimal(len(values)))))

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

    def _flex_super(self, key, length, multiplier, candle):
        atr = self._atr(key + ":atr", length, candle)
        if atr is None: return None, False
        upper = (candle.HighPrice + candle.LowPrice) / Decimal(2) + multiplier * atr; lower = (candle.HighPrice + candle.LowPrice) / Decimal(2) - multiplier * atr
        old = self._super_states.get(key)
        if old is None: up = candle.ClosePrice >= (candle.HighPrice + candle.LowPrice) / Decimal(2)
        else:
            upper = upper if upper < old[0] or old[2] > old[0] else old[0]; lower = lower if lower > old[1] or old[2] < old[1] else old[1]
            up = candle.ClosePrice > lower if old[3] else candle.ClosePrice >= upper
        self._super_states[key] = (upper, lower, candle.ClosePrice, up)
        return (lower if up else upper), up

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

    def CreateClone(self):
        return double_vegas_super_trend_enhanced_strategy()
