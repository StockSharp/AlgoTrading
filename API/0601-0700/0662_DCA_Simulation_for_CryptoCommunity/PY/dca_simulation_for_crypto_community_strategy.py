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

class dca_simulation_for_crypto_community_strategy(Strategy):
    """DCA Simulation for CryptoCommunity Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(dca_simulation_for_crypto_community_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["BaseAmount"] = self.Param("BaseAmount", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("BaseAmount", "BaseAmount threshold.", "Parameters")
        self._settings["DcaAmount"] = self.Param("DcaAmount", Decimal.Parse("10", CultureInfo.InvariantCulture)).SetDisplay("DcaAmount", "DcaAmount threshold.", "Parameters")
        self._settings["DcaEveryCandles"] = self.Param("DcaEveryCandles", 30).SetDisplay("DcaEveryCandles", "DcaEveryCandles calculation length.", "Parameters")
        self._settings["IsDcaEnabled"] = self.Param("IsDcaEnabled", True).SetDisplay("IsDcaEnabled", "IsDcaEnabled switch.", "Parameters")
        self._settings["SafetyAmount"] = self.Param("SafetyAmount", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("SafetyAmount", "SafetyAmount threshold.", "Parameters")
        self._settings["SafetyDeviationPercent"] = self.Param("SafetyDeviationPercent", Decimal.Parse("15", CultureInfo.InvariantCulture)).SetDisplay("SafetyDeviationPercent", "SafetyDeviationPercent threshold.", "Parameters")
        self._settings["IsSafetyEnabled"] = self.Param("IsSafetyEnabled", True).SetDisplay("IsSafetyEnabled", "IsSafetyEnabled switch.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("1000", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["TrailPercent"] = self.Param("TrailPercent", Decimal.Parse("25", CultureInfo.InvariantCulture)).SetDisplay("TrailPercent", "TrailPercent threshold.", "Parameters")
        self._settings["IsTrailingEnabled"] = self.Param("IsTrailingEnabled", True).SetDisplay("IsTrailingEnabled", "IsTrailingEnabled switch.", "Parameters")
        self._settings["StartDate"] = self.Param("StartDate", DateTime(2021, 11, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("StartDate", "Inclusive first investment date.", "Parameters")
        self._settings["EndDate"] = self.Param("EndDate", DateTime(9999, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("EndDate", "Exclusive last investment date.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._entry_price = self._filled_position = self._peak = self._profit_peak = Decimal(0); self._armed = False; self._bar = self._entry_bar = 0
        self.OwnTradeReceived += self._on_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def BaseAmount(self):
        return self._settings["BaseAmount"].Value

    @BaseAmount.setter
    def BaseAmount(self, value):
        self._settings["BaseAmount"].Value = value

    @property
    def DcaAmount(self):
        return self._settings["DcaAmount"].Value

    @DcaAmount.setter
    def DcaAmount(self, value):
        self._settings["DcaAmount"].Value = value

    @property
    def DcaEveryCandles(self):
        return self._settings["DcaEveryCandles"].Value

    @DcaEveryCandles.setter
    def DcaEveryCandles(self, value):
        self._settings["DcaEveryCandles"].Value = value

    @property
    def IsDcaEnabled(self):
        return self._settings["IsDcaEnabled"].Value

    @IsDcaEnabled.setter
    def IsDcaEnabled(self, value):
        self._settings["IsDcaEnabled"].Value = value

    @property
    def SafetyAmount(self):
        return self._settings["SafetyAmount"].Value

    @SafetyAmount.setter
    def SafetyAmount(self, value):
        self._settings["SafetyAmount"].Value = value

    @property
    def SafetyDeviationPercent(self):
        return self._settings["SafetyDeviationPercent"].Value

    @SafetyDeviationPercent.setter
    def SafetyDeviationPercent(self, value):
        self._settings["SafetyDeviationPercent"].Value = value

    @property
    def IsSafetyEnabled(self):
        return self._settings["IsSafetyEnabled"].Value

    @IsSafetyEnabled.setter
    def IsSafetyEnabled(self, value):
        self._settings["IsSafetyEnabled"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    @property
    def TrailPercent(self):
        return self._settings["TrailPercent"].Value

    @TrailPercent.setter
    def TrailPercent(self, value):
        self._settings["TrailPercent"].Value = value

    @property
    def IsTrailingEnabled(self):
        return self._settings["IsTrailingEnabled"].Value

    @IsTrailingEnabled.setter
    def IsTrailingEnabled(self, value):
        self._settings["IsTrailingEnabled"].Value = value

    @property
    def StartDate(self):
        return self._settings["StartDate"].Value

    @StartDate.setter
    def StartDate(self, value):
        self._settings["StartDate"].Value = value

    @property
    def EndDate(self):
        return self._settings["EndDate"].Value

    @EndDate.setter
    def EndDate(self, value):
        self._settings["EndDate"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(dca_simulation_for_crypto_community_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entry_price = self._filled_position = self._peak = self._profit_peak = Decimal(0); self._armed = False; self._bar = self._entry_bar = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BaseAmount <= 0 or self.DcaAmount <= 0 or self.SafetyAmount <= 0 or self.DcaEveryCandles < 1 or not (0 < self.SafetyDeviationPercent < 100) or self.TakeProfitPercent <= 0 or not (0 < self.TrailPercent < 100) or self.StartDate >= self.EndDate:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dca_simulation_for_crypto_community_strategy, self).OnStarted2(time)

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
        self._bar += 1
        if not self._can_trade(): return
        if candle.OpenTime.Date >= self.EndDate.Date:
            if self.Position > 0: self._move_to(Decimal(0))
            return
        if candle.OpenTime.Date < self.StartDate.Date: return
        budget = Decimal(0)
        if self.Position == 0:
            self._entry_bar = self._bar; self._peak = candle.ClosePrice; self._profit_peak = Decimal(0); self._armed = False; budget = self.BaseAmount
        elif self.Position > 0:
            self._peak = max(self._peak, candle.ClosePrice)
            if candle.ClosePrice >= self._entry_price * (Decimal(1) + self.TakeProfitPercent / Decimal(100)):
                self._armed = True; self._profit_peak = max(self._profit_peak, candle.ClosePrice)
            if self._armed and (not self.IsTrailingEnabled or candle.ClosePrice <= self._profit_peak * (Decimal(1) - self.TrailPercent / Decimal(100))):
                self._move_to(Decimal(0)); return
            if self.IsSafetyEnabled and candle.ClosePrice <= self._peak * (Decimal(1) - self.SafetyDeviationPercent / Decimal(100)):
                budget = self.SafetyAmount; self._peak = candle.ClosePrice
            elif self.IsDcaEnabled and (self._bar - self._entry_bar) % self.DcaEveryCandles == 0: budget = self.DcaAmount
        quantity = self._quote_volume(budget, candle.ClosePrice)
        if quantity > 0: self._move_to(self.Position + quantity)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _on_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position):
            self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position):
            self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        self._filled_position = current

    def _quote_volume(self, budget, price):
        if budget <= 0 or price <= 0: return Decimal(0)
        step = self.Security.VolumeStep
        if step is None or step <= 0: step = Decimal(1) / Decimal(1000)
        maximum = self.Security.MaxVolume
        if maximum is None or maximum <= 0: maximum = Decimal.MaxValue
        quantity = Math.Floor(min(budget / price, maximum) / step) * step
        minimum = self.Security.MinVolume
        return quantity if quantity > 0 and not (minimum is not None and minimum > 0 and quantity < minimum) else Decimal(0)

    def CreateClone(self):
        return dca_simulation_for_crypto_community_strategy()
