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
from StockSharp.Messages import Extensions as MessageExtensions
from StockSharp.Algo.Indicators import SuperTrend, DecimalIndicatorValue, CandleIndicatorValue

class dual_super_trend_vix_filter_strategy(Strategy):
    """Dual SuperTrend VIX Filter trading rules."""

    def __init__(self):
        super(dual_super_trend_vix_filter_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["SupertrendLength1"] = self.Param("SupertrendLength1", 13).SetDisplay("SupertrendLength1", "SupertrendLength1 calculation length.", "Parameters")
        self._settings["SupertrendMultiplier1"] = self.Param("SupertrendMultiplier1", Decimal.Parse("3.5", CultureInfo.InvariantCulture)).SetDisplay("SupertrendMultiplier1", "SupertrendMultiplier1 threshold.", "Parameters")
        self._settings["SupertrendLength2"] = self.Param("SupertrendLength2", 8).SetDisplay("SupertrendLength2", "SupertrendLength2 calculation length.", "Parameters")
        self._settings["SupertrendMultiplier2"] = self.Param("SupertrendMultiplier2", Decimal.Parse("5", CultureInfo.InvariantCulture)).SetDisplay("SupertrendMultiplier2", "SupertrendMultiplier2 threshold.", "Parameters")
        self._settings["UseVixFilter"] = self.Param("UseVixFilter", True).SetDisplay("UseVixFilter", "UseVixFilter switch.", "Parameters")
        self._settings["VixSecurity"] = self.Param[Security]("VixSecurity", None).SetDisplay("VixSecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._settings["Lookback"] = self.Param("Lookback", 252).SetDisplay("Lookback", "Lookback calculation length.", "Parameters")
        self._settings["TrendPeriod"] = self.Param("TrendPeriod", 10).SetDisplay("TrendPeriod", "TrendPeriod calculation length.", "Parameters")
        self._settings["StdDevMultiplier"] = self.Param("StdDevMultiplier", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("StdDevMultiplier", "StdDevMultiplier threshold.", "Parameters")
        self._settings["EnableLong"] = self.Param("EnableLong", True).SetDisplay("EnableLong", "EnableLong switch.", "Parameters")
        self._settings["EnableShort"] = self.Param("EnableShort", True).SetDisplay("EnableShort", "EnableShort switch.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}

        self._indicators = {}
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def SupertrendLength1(self):
        return self._settings["SupertrendLength1"].Value

    @SupertrendLength1.setter
    def SupertrendLength1(self, value):
        self._settings["SupertrendLength1"].Value = value

    @property
    def SupertrendMultiplier1(self):
        return self._settings["SupertrendMultiplier1"].Value

    @SupertrendMultiplier1.setter
    def SupertrendMultiplier1(self, value):
        self._settings["SupertrendMultiplier1"].Value = value

    @property
    def SupertrendLength2(self):
        return self._settings["SupertrendLength2"].Value

    @SupertrendLength2.setter
    def SupertrendLength2(self, value):
        self._settings["SupertrendLength2"].Value = value

    @property
    def SupertrendMultiplier2(self):
        return self._settings["SupertrendMultiplier2"].Value

    @SupertrendMultiplier2.setter
    def SupertrendMultiplier2(self, value):
        self._settings["SupertrendMultiplier2"].Value = value

    @property
    def IsVixFilterUsed(self):
        return self._settings["UseVixFilter"].Value

    @IsVixFilterUsed.setter
    def IsVixFilterUsed(self, value):
        self._settings["UseVixFilter"].Value = value

    @property
    def VixSecurity(self):
        return self._settings["VixSecurity"].Value

    @VixSecurity.setter
    def VixSecurity(self, value):
        self._settings["VixSecurity"].Value = value

    @property
    def Lookback(self):
        return self._settings["Lookback"].Value

    @Lookback.setter
    def Lookback(self, value):
        self._settings["Lookback"].Value = value

    @property
    def TrendPeriod(self):
        return self._settings["TrendPeriod"].Value

    @TrendPeriod.setter
    def TrendPeriod(self, value):
        self._settings["TrendPeriod"].Value = value

    @property
    def StdDevMultiplier(self):
        return self._settings["StdDevMultiplier"].Value

    @StdDevMultiplier.setter
    def StdDevMultiplier(self, value):
        self._settings["StdDevMultiplier"].Value = value

    @property
    def IsLongEnabled(self):
        return self._settings["EnableLong"].Value

    @IsLongEnabled.setter
    def IsLongEnabled(self, value):
        self._settings["EnableLong"].Value = value

    @property
    def IsShortEnabled(self):
        return self._settings["EnableShort"].Value

    @IsShortEnabled.setter
    def IsShortEnabled(self, value):
        self._settings["EnableShort"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        if not self.IsVixFilterUsed: return [ValueTuple[Security, DataType](self.Security, self.CandleType)]
        self._require_input()
        return [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.VixSecurity, self.CandleType)]

    def OnReseted(self):
        super(dual_super_trend_vix_filter_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}

        self._indicators = {}
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.SupertrendLength1, self.SupertrendLength2, self.TrendPeriod) < 1 or min(self.SupertrendMultiplier1, self.SupertrendMultiplier2) <= 0 or self.Lookback < 2 or self.StdDevMultiplier < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dual_super_trend_vix_filter_strategy, self).OnStarted2(time)

        if self.IsVixFilterUsed:
            self._require_input()
            self.SubscribeCandles(self.CandleType, True, self.VixSecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        external = None
        if not self.IsVixFilterUsed:
            if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time: return
            primary = candle
        else:
            if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
            self._latest[candle.SecurityId] = candle
            primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.VixSecurity.Id, None))
            if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        first, up1 = self._super("first", self.SupertrendLength1, self.SupertrendMultiplier1, primary); second, up2 = self._super("second", self.SupertrendLength2, self.SupertrendMultiplier2, primary)
        long_vix = short_vix = True
        if self.IsVixFilterUsed:
            values = self._window("vix", external.ClosePrice, max(self.Lookback, self.TrendPeriod + 1))
            if len(values) < max(self.Lookback, self.TrendPeriod + 1): return
            lookback = values[-self.Lookback:]; mean = sum(lookback, Decimal(0)) / Decimal(len(lookback)); long_vix = external.ClosePrice > mean; short_vix = external.ClosePrice > mean + self.StdDevMultiplier * self._sd(lookback) and external.ClosePrice > values[-1 - self.TrendPeriod]
        if first is None or second is None or not self._can_trade(): return
        if self.Position > 0 and (not up1 or not up2) or self.Position < 0 and (up1 or up2): self._move_to(Decimal(0))
        elif self.Position == 0 and self.IsLongEnabled and up1 and up2 and long_vix: self._move_to(self.Volume)
        elif self.Position == 0 and self.IsShortEnabled and not up1 and not up2 and short_vix: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    @staticmethod
    def _sd(values):
        mean = sum(values, Decimal(0)) / Decimal(len(values))
        return Convert.ToDecimal(Math.Sqrt(float(sum(((v - mean) * (v - mean) for v in values), Decimal(0)) / Decimal(len(values)))))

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

    def _require_input(self):
        if self.VixSecurity is None or self.Security is None or not self.VixSecurity.Id or self.VixSecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return dual_super_trend_vix_filter_strategy()
