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

class economic_policy_uncertainty_strategy(Strategy):
    """Economic Policy Uncertainty trading rules."""

    def __init__(self):
        super(economic_policy_uncertainty_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["SmaLength"] = self.Param("SmaLength", 2).SetDisplay("SmaLength", "SmaLength calculation length.", "Parameters")
        self._settings["Threshold"] = self.Param("Threshold", Decimal.Parse("187", CultureInfo.InvariantCulture)).SetDisplay("Threshold", "Threshold threshold.", "Parameters")
        self._settings["ExitPeriods"] = self.Param("ExitPeriods", 10).SetDisplay("ExitPeriods", "ExitPeriods calculation length.", "Parameters")
        self._settings["PolicySecurity"] = self.Param[Security]("PolicySecurity", None).SetDisplay("PolicySecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}
        self._previous_mean = None; self._held = 0; self._clock_position = Decimal(0)
        self.OwnTradeReceived += self._track_hold
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def SmaLength(self):
        return self._settings["SmaLength"].Value

    @SmaLength.setter
    def SmaLength(self, value):
        self._settings["SmaLength"].Value = value

    @property
    def Threshold(self):
        return self._settings["Threshold"].Value

    @Threshold.setter
    def Threshold(self, value):
        self._settings["Threshold"].Value = value

    @property
    def ExitPeriods(self):
        return self._settings["ExitPeriods"].Value

    @ExitPeriods.setter
    def ExitPeriods(self, value):
        self._settings["ExitPeriods"].Value = value

    @property
    def PolicySecurity(self):
        return self._settings["PolicySecurity"].Value

    @PolicySecurity.setter
    def PolicySecurity(self, value):
        self._settings["PolicySecurity"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._require_input()
        return [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.PolicySecurity, self.CandleType)]

    def OnReseted(self):
        super(economic_policy_uncertainty_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}
        self._previous_mean = None; self._held = 0; self._clock_position = Decimal(0)
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.SmaLength < 1 or self.Threshold <= 0 or self.ExitPeriods < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(economic_policy_uncertainty_strategy, self).OnStarted2(time)

        self._require_input()
        self.SubscribeCandles(self.CandleType, True, self.PolicySecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
        self._latest[candle.SecurityId] = candle
        primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.PolicySecurity.Id, None))
        if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        average = self._mean("policy", self.SmaLength, external.ClosePrice)
        if average is None: return
        before = self._previous_mean; self._previous_mean = average
        if self.Position > 0: self._held += 1
        if not self._can_trade(): return
        if self.Position > 0 and self._held >= self.ExitPeriods: self._move_to(Decimal(0))
        elif self.Position == 0 and before is not None and before <= self.Threshold and average > self.Threshold: self._move_to(self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _track_hold(self, subscription, trade):
        if self.Position == 0 or self._clock_position == 0: self._held = 0
        self._clock_position = self.Position

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _require_input(self):
        if self.PolicySecurity is None or self.Security is None or not self.PolicySecurity.Id or self.PolicySecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return economic_policy_uncertainty_strategy()
