import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Messages import Extensions as MessageExtensions

class crypto_mvrv_z_score_strategy(Strategy):
    """Crypto MVRV ZScore Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(crypto_mvrv_z_score_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["ZScoreCalculationPeriod"] = self.Param("ZScoreCalculationPeriod", 252).SetDisplay("ZScoreCalculationPeriod", "ZScoreCalculationPeriod calculation length.", "Parameters")
        self._settings["LongEntryThreshold"] = self.Param("LongEntryThreshold", Decimal.Parse("0.382", CultureInfo.InvariantCulture)).SetDisplay("LongEntryThreshold", "LongEntryThreshold threshold.", "Parameters")
        self._settings["ShortEntryThreshold"] = self.Param("ShortEntryThreshold", Decimal.Parse("-0.382", CultureInfo.InvariantCulture)).SetDisplay("ShortEntryThreshold", "ShortEntryThreshold threshold.", "Parameters")
        self._settings["TradeDirection"] = self.Param[Nullable[Sides]]("TradeDirection", Nullable[Sides]()).SetDisplay("TradeDirection", "Allowed entry direction; null allows both and opposite signals always close.", "Parameters")
        self._settings["RealizedValueSecurity"] = self.Param[Security]("RealizedValueSecurity", None).SetDisplay("RealizedValueSecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}
        self._spreads = []; self._previous_z = None

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def ZScoreCalculationPeriod(self):
        return self._settings["ZScoreCalculationPeriod"].Value

    @ZScoreCalculationPeriod.setter
    def ZScoreCalculationPeriod(self, value):
        self._settings["ZScoreCalculationPeriod"].Value = value

    @property
    def LongEntryThreshold(self):
        return self._settings["LongEntryThreshold"].Value

    @LongEntryThreshold.setter
    def LongEntryThreshold(self, value):
        self._settings["LongEntryThreshold"].Value = value

    @property
    def ShortEntryThreshold(self):
        return self._settings["ShortEntryThreshold"].Value

    @ShortEntryThreshold.setter
    def ShortEntryThreshold(self, value):
        self._settings["ShortEntryThreshold"].Value = value

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

    @property
    def RealizedValueSecurity(self):
        return self._settings["RealizedValueSecurity"].Value

    @RealizedValueSecurity.setter
    def RealizedValueSecurity(self, value):
        self._settings["RealizedValueSecurity"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._require_input()
        return [(self.Security, self.CandleType), (self.RealizedValueSecurity, self.CandleType)]

    def OnReseted(self):
        super(crypto_mvrv_z_score_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}
        self._spreads = []; self._previous_z = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.ZScoreCalculationPeriod < 2 or self.ShortEntryThreshold >= self.LongEntryThreshold or self.TradeDirection not in (None, Sides.Buy, Sides.Sell):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(crypto_mvrv_z_score_strategy, self).OnStarted2(time)

        self._require_input()
        self.SubscribeCandles(self.CandleType, True, self.RealizedValueSecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
        self._latest[candle.SecurityId] = candle
        primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.RealizedValueSecurity.Id, None))
        if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        self._spreads.append(primary.ClosePrice - external.ClosePrice)
        if len(self._spreads) > self.ZScoreCalculationPeriod: self._spreads.pop(0)
        if len(self._spreads) < self.ZScoreCalculationPeriod: return
        average = sum(self._spreads, Decimal(0)) / Decimal(len(self._spreads))
        variance = sum(((v - average) * (v - average) for v in self._spreads), Decimal(0)) / Decimal(len(self._spreads))
        if variance <= 0: self._previous_z = None; return
        z = (self._spreads[-1] - average) / Decimal(Math.Sqrt(float(variance)))
        up = self._previous_z is not None and self._previous_z <= self.LongEntryThreshold and z > self.LongEntryThreshold
        down = self._previous_z is not None and self._previous_z >= self.ShortEntryThreshold and z < self.ShortEntryThreshold
        self._previous_z = z
        if not self._can_trade(): return
        if up: self._move_to(self.Volume if self.TradeDirection != Sides.Sell else max(self.Position, Decimal(0)))
        elif down: self._move_to(-self.Volume if self.TradeDirection != Sides.Buy else min(self.Position, Decimal(0)))

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _require_input(self):
        if self.RealizedValueSecurity is None or self.Security is None or not self.RealizedValueSecurity.Id or self.RealizedValueSecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return crypto_mvrv_z_score_strategy()
