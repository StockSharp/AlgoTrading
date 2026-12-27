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
from StockSharp.Algo.Indicators import AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class daily_bollinger_band_strategy(Strategy):
    """Daily Bollinger Band Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(daily_bollinger_band_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "BollingerLength calculation length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "BollingerMultiplier threshold.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "AtrLength calculation length.", "Parameters")
        self._settings["AccountCapital"] = self.Param("AccountCapital", Decimal.Parse("100000", CultureInfo.InvariantCulture)).SetDisplay("AccountCapital", "AccountCapital threshold.", "Parameters")
        self._settings["RiskPercent"] = self.Param("RiskPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("RiskPercent", "RiskPercent threshold.", "Parameters")
        self._settings["AtrRiskMultiplier"] = self.Param("AtrRiskMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("AtrRiskMultiplier", "AtrRiskMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._atr = None; self._closes = []; self._previous_close = self._previous_mid = self._previous_upper = self._previous_lower = None

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def BollingerLength(self):
        return self._settings["BollingerLength"].Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._settings["BollingerLength"].Value = value

    @property
    def BollingerMultiplier(self):
        return self._settings["BollingerMultiplier"].Value

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._settings["BollingerMultiplier"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AccountCapital(self):
        return self._settings["AccountCapital"].Value

    @AccountCapital.setter
    def AccountCapital(self, value):
        self._settings["AccountCapital"].Value = value

    @property
    def RiskPercent(self):
        return self._settings["RiskPercent"].Value

    @RiskPercent.setter
    def RiskPercent(self, value):
        self._settings["RiskPercent"].Value = value

    @property
    def AtrRiskMultiplier(self):
        return self._settings["AtrRiskMultiplier"].Value

    @AtrRiskMultiplier.setter
    def AtrRiskMultiplier(self, value):
        self._settings["AtrRiskMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(daily_bollinger_band_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._atr = None; self._closes = []; self._previous_close = self._previous_mid = self._previous_upper = self._previous_lower = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0 or self.AtrLength < 1 or self.AccountCapital <= 0 or not (0 < self.RiskPercent <= 100) or self.AtrRiskMultiplier <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        super(daily_bollinger_band_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._atr)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        atr_value = self._atr.Process(CandleIndicatorValue(self._atr, candle)); self._closes.append(candle.ClosePrice)
        if len(self._closes) > self.BollingerLength: self._closes.pop(0)
        if len(self._closes) < self.BollingerLength: return
        mid = sum(self._closes, Decimal(0)) / Decimal(len(self._closes))
        variance = sum(((v - mid) * (v - mid) for v in self._closes), Decimal(0)) / Decimal(len(self._closes))
        sd = Decimal(Math.Sqrt(float(variance))); upper = mid + self.BollingerMultiplier * sd; lower = mid - self.BollingerMultiplier * sd
        old_close, old_mid, old_upper, old_lower = self._previous_close, self._previous_mid, self._previous_upper, self._previous_lower
        self._previous_close = candle.ClosePrice; self._previous_mid = mid; self._previous_upper = upper; self._previous_lower = lower
        if not self._atr.IsFormed or atr_value.IsEmpty or not self._can_trade(): return
        if old_close is None: return
        if (self.Position > 0 and old_close >= old_mid and candle.ClosePrice < mid) or (self.Position < 0 and old_close <= old_mid and candle.ClosePrice > mid):
            self._move_to(Decimal(0)); return
        if self.Position != 0: return
        direction = 1 if old_close <= old_upper and candle.ClosePrice > upper and mid > old_mid and upper > old_upper and lower > old_lower else -1 if old_close >= old_lower and candle.ClosePrice < lower and mid < old_mid and upper < old_upper and lower < old_lower else 0
        if direction == 0: return
        quantity = self._quote_volume(self.AccountCapital * self.RiskPercent / Decimal(100), atr_value.GetValue[Decimal](None) * self.AtrRiskMultiplier)
        if quantity > 0: self._move_to(Decimal(direction) * quantity)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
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
        return daily_bollinger_band_strategy()
