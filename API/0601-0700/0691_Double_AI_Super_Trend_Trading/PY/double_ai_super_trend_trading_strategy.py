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
from StockSharp.Algo.Indicators import SuperTrend, DecimalIndicatorValue, CandleIndicatorValue

class double_ai_super_trend_trading_strategy(Strategy):
    """Double AI Super Trend Trading trading rules."""

    def __init__(self):
        super(double_ai_super_trend_trading_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["AtrPeriod1"] = self.Param("AtrPeriod1", 10).SetDisplay("AtrPeriod1", "AtrPeriod1 calculation length.", "Parameters")
        self._settings["Multiplier1"] = self.Param("Multiplier1", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("Multiplier1", "Multiplier1 threshold.", "Parameters")
        self._settings["AtrPeriod2"] = self.Param("AtrPeriod2", 20).SetDisplay("AtrPeriod2", "AtrPeriod2 calculation length.", "Parameters")
        self._settings["Multiplier2"] = self.Param("Multiplier2", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("Multiplier2", "Multiplier2 threshold.", "Parameters")
        self._settings["WmaLength1"] = self.Param("WmaLength1", 10).SetDisplay("WmaLength1", "WmaLength1 calculation length.", "Parameters")
        self._settings["WmaLength2"] = self.Param("WmaLength2", 20).SetDisplay("WmaLength2", "WmaLength2 calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._indicators = {}
        self._windows = {}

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
    def Multiplier1(self):
        return self._settings["Multiplier1"].Value

    @Multiplier1.setter
    def Multiplier1(self, value):
        self._settings["Multiplier1"].Value = value

    @property
    def AtrPeriod2(self):
        return self._settings["AtrPeriod2"].Value

    @AtrPeriod2.setter
    def AtrPeriod2(self, value):
        self._settings["AtrPeriod2"].Value = value

    @property
    def Multiplier2(self):
        return self._settings["Multiplier2"].Value

    @Multiplier2.setter
    def Multiplier2(self, value):
        self._settings["Multiplier2"].Value = value

    @property
    def WmaLength1(self):
        return self._settings["WmaLength1"].Value

    @WmaLength1.setter
    def WmaLength1(self, value):
        self._settings["WmaLength1"].Value = value

    @property
    def WmaLength2(self):
        return self._settings["WmaLength2"].Value

    @WmaLength2.setter
    def WmaLength2(self, value):
        self._settings["WmaLength2"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(double_ai_super_trend_trading_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._indicators = {}
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.AtrPeriod1, self.AtrPeriod2, self.WmaLength1, self.WmaLength2) < 1 or min(self.Multiplier1, self.Multiplier2) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(double_ai_super_trend_trading_strategy, self).OnStarted2(time)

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
        first, up1 = self._super("first", self.AtrPeriod1, self.Multiplier1, candle); second, up2 = self._super("second", self.AtrPeriod2, self.Multiplier2, candle)
        price1 = self._wma("price1", self.WmaLength1, candle.ClosePrice); price2 = self._wma("price2", self.WmaLength2, candle.ClosePrice)
        line1 = self._wma("line1", self.WmaLength1, first) if first is not None else None; line2 = self._wma("line2", self.WmaLength2, second) if second is not None else None
        if any(v is None for v in (line1, line2, price1, price2)) or not self._can_trade(): return
        if self.Position > 0 and not up1 or self.Position < 0 and up1: self._move_to(Decimal(0))
        elif up1 and up2 and price1 > line1 and price2 > line2 and self.Position <= 0: self._move_to(self.Volume)
        elif not up1 and not up2 and price1 < line1 and price2 < line2 and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _wma(self, key, length, value):
        values = self._window(key, value, length)
        return sum((v * Decimal(i + 1) for i, v in enumerate(values)), Decimal(0)) / (Decimal(length) * Decimal(length + 1) / Decimal(2)) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _super(self, key, length, multiplier, candle):
        if key not in self._indicators:
            indicator = SuperTrend(); indicator.Length = length; indicator.Multiplier = multiplier; self._indicators[key] = indicator
        indicator = self._indicators[key]; result = indicator.Process(CandleIndicatorValue(indicator, candle))
        return (result.GetValue[Decimal](None), result.IsUpTrend) if indicator.IsFormed and not result.IsEmpty else (None, False)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def CreateClone(self):
        return double_ai_super_trend_trading_strategy()
