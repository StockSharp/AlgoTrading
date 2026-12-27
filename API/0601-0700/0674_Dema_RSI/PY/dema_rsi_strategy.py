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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, SimpleMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class dema_rsi_strategy(Strategy):
    """Dema RSI Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(dema_rsi_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["MaLength"] = self.Param("MaLength", 20).SetDisplay("MaLength", "MaLength calculation length.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._settings["RsiSmoothingLength"] = self.Param("RsiSmoothingLength", 5).SetDisplay("RsiSmoothingLength", "RsiSmoothingLength calculation length.", "Parameters")
        self._settings["TakeProfitPoints"] = self.Param("TakeProfitPoints", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPoints", "TakeProfitPoints threshold.", "Parameters")
        self._settings["TrailStopPoints"] = self.Param("TrailStopPoints", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("TrailStopPoints", "TrailStopPoints threshold.", "Parameters")
        self._settings["UseSession"] = self.Param("UseSession", False).SetDisplay("UseSession", "UseSession switch.", "Parameters")
        self._settings["SessionStart"] = self.Param("SessionStart", TimeSpan.FromHours(9)).SetDisplay("SessionStart", "Inclusive UTC session start.", "Parameters")
        self._settings["SessionEnd"] = self.Param("SessionEnd", TimeSpan.FromHours(17)).SetDisplay("SessionEnd", "Exclusive UTC session end.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._ema1 = self._ema2 = self._rsi = self._smooth = None
        self._previous_rsi = self._previous_smooth = None

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def MaLength(self):
        return self._settings["MaLength"].Value

    @MaLength.setter
    def MaLength(self, value):
        self._settings["MaLength"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def RsiSmoothingLength(self):
        return self._settings["RsiSmoothingLength"].Value

    @RsiSmoothingLength.setter
    def RsiSmoothingLength(self, value):
        self._settings["RsiSmoothingLength"].Value = value

    @property
    def TakeProfitPoints(self):
        return self._settings["TakeProfitPoints"].Value

    @TakeProfitPoints.setter
    def TakeProfitPoints(self, value):
        self._settings["TakeProfitPoints"].Value = value

    @property
    def TrailStopPoints(self):
        return self._settings["TrailStopPoints"].Value

    @TrailStopPoints.setter
    def TrailStopPoints(self, value):
        self._settings["TrailStopPoints"].Value = value

    @property
    def IsSessionUsed(self):
        return self._settings["UseSession"].Value

    @IsSessionUsed.setter
    def IsSessionUsed(self, value):
        self._settings["UseSession"].Value = value

    @property
    def SessionStart(self):
        return self._settings["SessionStart"].Value

    @SessionStart.setter
    def SessionStart(self, value):
        self._settings["SessionStart"].Value = value

    @property
    def SessionEnd(self):
        return self._settings["SessionEnd"].Value

    @SessionEnd.setter
    def SessionEnd(self, value):
        self._settings["SessionEnd"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(dema_rsi_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._ema1 = self._ema2 = self._rsi = self._smooth = None
        self._previous_rsi = self._previous_smooth = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.MaLength < 1 or self.RsiLength < 1 or self.RsiSmoothingLength < 1 or self.TakeProfitPoints < 0 or self.TrailStopPoints < 0 or self.SessionStart < TimeSpan.Zero or self.SessionEnd < TimeSpan.Zero or self.SessionStart >= TimeSpan.FromDays(1) or self.SessionEnd >= TimeSpan.FromDays(1):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema1 = ExponentialMovingAverage(); self._ema1.Length = self.MaLength
        self._ema2 = ExponentialMovingAverage(); self._ema2.Length = self.MaLength
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        self._smooth = SimpleMovingAverage(); self._smooth.Length = self.RsiSmoothingLength
        super(dema_rsi_strategy, self).OnStarted2(time)
        if self.Security.PriceStep is not None and self.Security.PriceStep > 0 and (self.TakeProfitPoints > 0 or self.TrailStopPoints > 0):
            self.StartProtection(Unit(self.TakeProfitPoints * self.Security.PriceStep, UnitTypes.Absolute), Unit(self.TrailStopPoints * self.Security.PriceStep, UnitTypes.Absolute), self.TrailStopPoints > 0, useMarketOrders=True)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            pane = self.CreateChartArea()
            self._plot(pane, self._rsi)
            self._plot(pane, self._smooth)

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
        first = self._read(self._ema1, candle.ClosePrice, candle.OpenTime)
        if first is None: return
        second = self._read(self._ema2, first, candle.OpenTime)
        if second is None: return
        rsi = self._read(self._rsi, Decimal(2) * first - second, candle.OpenTime)
        if rsi is None: return
        smooth = self._read(self._smooth, rsi, candle.OpenTime); old_rsi = self._previous_rsi; old_smooth = self._previous_smooth
        self._previous_rsi = rsi; self._previous_smooth = smooth
        if smooth is None or not self._can_trade() or not self._in_session(self.CurrentTime.TimeOfDay): return
        if old_rsi is not None and old_smooth is not None and old_rsi <= old_smooth and rsi > smooth and self.Position <= 0: self._move_to(self.Volume)
        elif old_rsi is not None and old_smooth is not None and old_rsi >= old_smooth and rsi < smooth and self.Position >= 0: self._move_to(-self.Volume)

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
    def _in_session(self, time):
        return not self.IsSessionUsed or self.SessionStart == self.SessionEnd or ((time >= self.SessionStart and time < self.SessionEnd) if self.SessionStart < self.SessionEnd else (time >= self.SessionStart or time < self.SessionEnd))

    def CreateClone(self):
        return dema_rsi_strategy()
