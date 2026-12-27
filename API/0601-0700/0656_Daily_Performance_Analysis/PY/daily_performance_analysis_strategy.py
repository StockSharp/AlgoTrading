import clr
clr.AddReference("Ecng.Logging")
import Ecng.Logging
clr.ImportExtensions(Ecng.Logging)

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

class daily_performance_analysis_strategy(Strategy):
    """Daily Performance Analysis Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(daily_performance_analysis_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 10).SetDisplay("AtrLength", "AtrLength calculation length.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "AtrMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._atr = None; self._upper = self._lower = self._previous_close = self._average_fill = self._filled_position = Decimal(0); self._direction = 0
        self._weekday_profit = [Decimal(0)] * 7; self._monthday_profit = [Decimal(0)] * 31
        self.OwnTradeReceived += self._on_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(daily_performance_analysis_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._atr = None; self._upper = self._lower = self._previous_close = self._average_fill = self._filled_position = Decimal(0); self._direction = 0
        self._weekday_profit = [Decimal(0)] * 7; self._monthday_profit = [Decimal(0)] * 31

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.AtrLength < 1 or self.AtrMultiplier <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        super(daily_performance_analysis_strategy, self).OnStarted2(time)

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
        result = self._atr.Process(CandleIndicatorValue(self._atr, candle)); previous_close = self._previous_close; self._previous_close = candle.ClosePrice
        if not self._atr.IsFormed or result.IsEmpty: return
        distance = result.GetValue[Decimal](None) * self.AtrMultiplier; middle = (candle.HighPrice + candle.LowPrice) / Decimal(2)
        upper, lower = middle + distance, middle - distance; old_direction = self._direction
        if self._direction == 0: self._direction = 1
        else:
            upper = upper if upper < self._upper or previous_close > self._upper else self._upper
            lower = lower if lower > self._lower or previous_close < self._lower else self._lower
            if self._direction < 0 and candle.ClosePrice > upper: self._direction = 1
            elif self._direction > 0 and candle.ClosePrice < lower: self._direction = -1
        self._upper = upper; self._lower = lower
        if old_direction != 0 and self._direction != old_direction and self._can_trade(): self._move_to(Decimal(self._direction) * self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _on_fill(self, subscription, trade):
        signed = trade.Trade.TradeVolume if trade.Order.Side == Sides.Buy else -trade.Trade.TradeVolume
        if self._filled_position != 0 and Math.Sign(self._filled_position) != Math.Sign(signed):
            closed = min(abs(self._filled_position), abs(signed)); profit = closed * (trade.Trade.TradePrice - self._average_fill) * Decimal(Math.Sign(self._filled_position))
            self._weekday_profit[int(self.CurrentTime.DayOfWeek)] += profit; self._monthday_profit[self.CurrentTime.Day - 1] += profit
            self.AddInfoLog("Realized {0}: weekday={1}, monthday={2}, profit={3}", self.CurrentTime, self.CurrentTime.DayOfWeek, self.CurrentTime.Day, profit)
        if self.Position != 0 and Math.Sign(self.Position) != Math.Sign(self._filled_position): self._average_fill = trade.Trade.TradePrice
        elif abs(self.Position) > abs(self._filled_position): self._average_fill = (self._average_fill * abs(self._filled_position) + trade.Trade.TradePrice * abs(signed)) / abs(self.Position)
        self._filled_position = self.Position

    def GetWeekdayProfit(self, day):
        return self._weekday_profit[int(day)]

    def GetMonthdayProfit(self, day):
        return self._monthday_profit[day - 1]

    def CreateClone(self):
        return daily_performance_analysis_strategy()
