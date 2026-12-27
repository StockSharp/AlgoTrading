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

class dynamic_volatility_differential_model_strategy(Strategy):
    """Dynamic Volatility Differential Model trading rules."""

    def __init__(self):
        super(dynamic_volatility_differential_model_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Length"] = self.Param("Length", 5).SetDisplay("Length", "Length calculation length.", "Parameters")
        self._settings["StdevMultiplier"] = self.Param("StdevMultiplier", Decimal.Parse("7.1", CultureInfo.InvariantCulture)).SetDisplay("StdevMultiplier", "StdevMultiplier threshold.", "Parameters")
        self._settings["VolatilitySecurity"] = self.Param[Security]("VolatilitySecurity", None).SetDisplay("VolatilitySecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._settings["VolatilitySymbol"] = self.Param("VolatilitySymbol", "TVC:VIX").SetDisplay("VolatilitySymbol", "VolatilitySymbol selection.", "Parameters")
        self._settings["AnnualizationPeriods"] = self.Param("AnnualizationPeriods", 105120).SetDisplay("AnnualizationPeriods", "Return observations per year; 365 continuous days at the default five-minute interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}
        self._previous_price = self._previous_spread = None
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def Length(self):
        return self._settings["Length"].Value

    @Length.setter
    def Length(self, value):
        self._settings["Length"].Value = value

    @property
    def StdevMultiplier(self):
        return self._settings["StdevMultiplier"].Value

    @StdevMultiplier.setter
    def StdevMultiplier(self, value):
        self._settings["StdevMultiplier"].Value = value

    @property
    def VolatilitySecurity(self):
        return self._settings["VolatilitySecurity"].Value

    @VolatilitySecurity.setter
    def VolatilitySecurity(self, value):
        self._settings["VolatilitySecurity"].Value = value

    @property
    def VolatilitySymbol(self):
        return self._settings["VolatilitySymbol"].Value

    @VolatilitySymbol.setter
    def VolatilitySymbol(self, value):
        self._settings["VolatilitySymbol"].Value = value

    @property
    def AnnualizationPeriods(self):
        return self._settings["AnnualizationPeriods"].Value

    @AnnualizationPeriods.setter
    def AnnualizationPeriods(self, value):
        self._settings["AnnualizationPeriods"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._require_input()
        return [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.VolatilitySecurity, self.CandleType)]

    def OnReseted(self):
        super(dynamic_volatility_differential_model_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}
        self._previous_price = self._previous_spread = None
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Length < 2 or self.StdevMultiplier <= 0 or self.AnnualizationPeriods < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dynamic_volatility_differential_model_strategy, self).OnStarted2(time)

        self._require_input()
        self.SubscribeCandles(self.CandleType, True, self.VolatilitySecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
        self._latest[candle.SecurityId] = candle
        primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.VolatilitySecurity.Id, None))
        if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        prior_price = self._previous_price; self._previous_price = primary.ClosePrice
        if prior_price is None or prior_price <= 0 or primary.ClosePrice <= 0: return
        returns = self._window("returns", Convert.ToDecimal(Math.Log(float(primary.ClosePrice / prior_price))), self.Length)
        if len(returns) < self.Length: return
        historical = Decimal(100) * Convert.ToDecimal(Math.Sqrt(self.AnnualizationPeriods)) * self._sd(returns); spread = external.ClosePrice - historical
        prior_spreads = self._windows.get("spread"); threshold = self._sd(prior_spreads) * self.StdevMultiplier if prior_spreads is not None and len(prior_spreads) == self.Length else None
        before = self._previous_spread; self._previous_spread = spread; self._window("spread", spread, self.Length)
        if not self._can_trade() or threshold is None or before is None: return
        if self.Position > 0 and before >= 0 and spread < 0 or self.Position < 0 and before <= 0 and spread > 0: self._move_to(Decimal(0))
        elif self.Position == 0 and spread > threshold: self._move_to(self.Volume)
        elif self.Position == 0 and spread < -threshold: self._move_to(-self.Volume)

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

    def _require_input(self):
        if self.VolatilitySecurity is None or self.Security is None or not self.VolatilitySecurity.Id or self.VolatilitySecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return dynamic_volatility_differential_model_strategy()
