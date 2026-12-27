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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class crypto_volatility_bitcoin_correlation_strategy(Strategy):
    """Crypto Volatility Bitcoin Correlation with finalized data and explicit inputs."""

    def __init__(self):
        super(crypto_volatility_bitcoin_correlation_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["VixFixLength"] = self.Param("VixFixLength", 22).SetDisplay("VixFixLength", "VixFixLength calculation length.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 50).SetDisplay("EmaLength", "EmaLength calculation length.", "Parameters")
        self._settings["VolatilitySecurity"] = self.Param[Security]("VolatilitySecurity", None).SetDisplay("VolatilitySecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}
        self._ema = None; self._closes = []; self._previous_vix = self._previous_external = None

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def VixFixLength(self):
        return self._settings["VixFixLength"].Value

    @VixFixLength.setter
    def VixFixLength(self, value):
        self._settings["VixFixLength"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def VolatilitySecurity(self):
        return self._settings["VolatilitySecurity"].Value

    @VolatilitySecurity.setter
    def VolatilitySecurity(self, value):
        self._settings["VolatilitySecurity"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._require_input()
        return [(self.Security, self.CandleType), (self.VolatilitySecurity, self.CandleType)]

    def OnReseted(self):
        super(crypto_volatility_bitcoin_correlation_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}
        self._ema = None; self._closes = []; self._previous_vix = self._previous_external = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.VixFixLength < 1 or self.EmaLength < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema = ExponentialMovingAverage(); self._ema.Length = self.EmaLength
        super(crypto_volatility_bitcoin_correlation_strategy, self).OnStarted2(time)

        self._require_input()
        self.SubscribeCandles(self.CandleType, True, self.VolatilitySecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
        self._latest[candle.SecurityId] = candle
        primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.VolatilitySecurity.Id, None))
        if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        ema = self._read(self._ema, primary.ClosePrice, primary.OpenTime); self._closes.append(primary.ClosePrice)
        if len(self._closes) > self.VixFixLength: self._closes.pop(0)
        if len(self._closes) < self.VixFixLength or max(self._closes) <= 0: return
        highest = max(self._closes); vix = Decimal(100) * (highest - primary.LowPrice) / highest
        rising = self._previous_vix is not None and vix > self._previous_vix and self._previous_external is not None and external.ClosePrice > self._previous_external
        self._previous_vix = vix; self._previous_external = external.ClosePrice
        if ema is None or not self._can_trade(): return
        if self.Position > 0 and primary.ClosePrice < ema: self._move_to(Decimal(0))
        elif self.Position == 0 and primary.ClosePrice > ema and rising: self._move_to(self.Volume)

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

    def _require_input(self):
        if self.VolatilitySecurity is None or self.Security is None or not self.VolatilitySecurity.Id or self.VolatilitySecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return crypto_volatility_bitcoin_correlation_strategy()
