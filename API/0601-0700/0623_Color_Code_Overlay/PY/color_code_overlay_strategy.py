import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security

class color_code_overlay_strategy(Strategy):
    """Color Code Overlay Strategy"""

    def __init__(self):
        super(color_code_overlay_strategy, self).__init__()
        self._settings = {}
        self._settings["TradeDirection"] = self.Param[Nullable[Sides]]("TradeDirection", Nullable[Sides]()).SetDisplay("TradeDirection", "Allowed entry side, or both when null.", "Parameters")
        self._settings["StartTime"] = self.Param("StartTime", TimeSpan.Zero).SetDisplay("StartTime", "UTC session start; wraparound is supported.", "Parameters")
        self._settings["EndTime"] = self.Param("EndTime", TimeSpan.FromDays(1)).SetDisplay("EndTime", "UTC session end, exclusive.", "Parameters")
        self._settings["StopLossPips"] = self.Param("StopLossPips", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("StopLossPips", "Stop distance in instrument price steps.", "Parameters")
        self._settings["TakeProfitPips"] = self.Param("TakeProfitPips", Decimal.Parse("200", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPips", "Profit distance in instrument price steps.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self.OwnTradeReceived += self._on_fill
        self._color = 0

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

    @property
    def StartTime(self):
        return self._settings["StartTime"].Value

    @StartTime.setter
    def StartTime(self, value):
        self._settings["StartTime"].Value = value

    @property
    def EndTime(self):
        return self._settings["EndTime"].Value

    @EndTime.setter
    def EndTime(self, value):
        self._settings["EndTime"].Value = value

    @property
    def StopLossPips(self):
        return self._settings["StopLossPips"].Value

    @StopLossPips.setter
    def StopLossPips(self, value):
        self._settings["StopLossPips"].Value = value

    @property
    def TakeProfitPips(self):
        return self._settings["TakeProfitPips"].Value

    @TakeProfitPips.setter
    def TakeProfitPips(self, value):
        self._settings["TakeProfitPips"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(color_code_overlay_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self._color = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.StartTime < TimeSpan.Zero or self.StartTime >= TimeSpan.FromDays(1) or self.EndTime < TimeSpan.Zero or self.EndTime > TimeSpan.FromDays(1) or self.StartTime == self.EndTime or self.StopLossPips <= 0 or self.TakeProfitPips <= 0 or self.Security.PriceStep is None or self.Security.PriceStep <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(color_code_overlay_strategy, self).OnStarted2(time)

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
        previous = self._color; span = candle.HighPrice - candle.LowPrice; body = candle.ClosePrice - candle.OpenPrice
        if span > 0 and Math.Abs(body) > span / Decimal(100): self._color = Math.Sign(body)
        if not self._can_trade(): return
        if self.Position != 0 and ((candle.LowPrice <= self._stop_price or candle.HighPrice >= self._target_price) if self.Position > 0 else (candle.HighPrice >= self._stop_price or candle.LowPrice <= self._target_price)):
            self._move_to(Decimal(0)); return
        time = candle.OpenTime.TimeOfDay
        inside = (time >= self.StartTime and time < self.EndTime) if self.StartTime < self.EndTime else (time >= self.StartTime or time < self.EndTime)
        if not inside: return
        if previous == -1 and self._color == 1: self._move_to(Decimal(0) if self.TradeDirection == Sides.Sell else self.Volume)
        elif previous == 1 and self._color == -1: self._move_to(Decimal(0) if self.TradeDirection == Sides.Buy else -self.Volume)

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
            self._reset_entry_levels()
        elif Math.Abs(current) > Math.Abs(self._filled_position):
            self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
            self._reset_entry_levels()
        self._filled_position = current


    def _reset_entry_levels(self):
        side = Decimal(Math.Sign(self.Position)); step = self.Security.PriceStep
        self._stop_price = self._entry_price - side * self.StopLossPips * step
        self._target_price = self._entry_price + side * self.TakeProfitPips * step

    def CreateClone(self):
        return color_code_overlay_strategy()
