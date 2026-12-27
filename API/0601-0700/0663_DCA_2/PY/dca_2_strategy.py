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
from StockSharp.Algo.Indicators import RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class dca_2_strategy(Strategy):
    """DCA Strategy 2 with finalized data and explicit inputs."""

    def __init__(self):
        super(dca_2_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["StartYear"] = self.Param("StartYear", 2021).SetDisplay("StartYear", "StartYear calculation length.", "Parameters")
        self._settings["EndYear"] = self.Param("EndYear", 9999).SetDisplay("EndYear", "EndYear calculation length.", "Parameters")
        self._settings["ExitPercent"] = self.Param("ExitPercent", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("ExitPercent", "ExitPercent threshold.", "Parameters")
        self._settings["ExitRsi"] = self.Param("ExitRsi", Decimal.Parse("70", CultureInfo.InvariantCulture)).SetDisplay("ExitRsi", "ExitRsi threshold.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._rsi = None; self._ha_open = self._ha_close = self._previous_rsi = None; self._end_reduced = False

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def StartYear(self):
        return self._settings["StartYear"].Value

    @StartYear.setter
    def StartYear(self, value):
        self._settings["StartYear"].Value = value

    @property
    def EndYear(self):
        return self._settings["EndYear"].Value

    @EndYear.setter
    def EndYear(self, value):
        self._settings["EndYear"].Value = value

    @property
    def ExitPercent(self):
        return self._settings["ExitPercent"].Value

    @ExitPercent.setter
    def ExitPercent(self, value):
        self._settings["ExitPercent"].Value = value

    @property
    def ExitRsi(self):
        return self._settings["ExitRsi"].Value

    @ExitRsi.setter
    def ExitRsi(self, value):
        self._settings["ExitRsi"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(dca_2_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._rsi = None; self._ha_open = self._ha_close = self._previous_rsi = None; self._end_reduced = False

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.StartYear < 1 or self.EndYear > 9999 or self.StartYear > self.EndYear or self.RsiLength < 1 or not (0 < self.ExitPercent <= 100) or not (0 < self.ExitRsi < 100):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        super(dca_2_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._rsi)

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
        was_red = self._ha_open is not None and self._ha_close < self._ha_open
        self._ha_open = (self._ha_open + self._ha_close) / Decimal(2) if self._ha_open is not None else (candle.OpenPrice + candle.ClosePrice) / Decimal(2)
        self._ha_close = (candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / Decimal(4)
        rsi = self._read(self._rsi, candle.ClosePrice, candle.OpenTime); previous = self._previous_rsi; self._previous_rsi = rsi
        if not self._can_trade(): return
        if self.CurrentTime.Year > self.EndYear:
            if not self._end_reduced: self._reduce(); self._end_reduced = True
            return
        if self.CurrentTime.Year < self.StartYear or rsi is None: return
        if self.Position > 0 and previous is not None and previous >= self.ExitRsi and rsi < self.ExitRsi:
            self._reduce(); return
        if was_red and self._ha_close > self._ha_open: self._move_to(self.Position + self.Volume)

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
    def _reduce(self):
        if self.Position <= 0: return
        step = self.Security.VolumeStep
        if step is None or step <= 0: step = Decimal(1) / Decimal(1000)
        quantity = Math.Floor(self.Position * self.ExitPercent / Decimal(100) / step) * step
        minimum = self.Security.MinVolume
        if quantity > 0 and not (minimum is not None and minimum > 0 and quantity < minimum): self._move_to(self.Position - quantity)

    def CreateClone(self):
        return dca_2_strategy()
