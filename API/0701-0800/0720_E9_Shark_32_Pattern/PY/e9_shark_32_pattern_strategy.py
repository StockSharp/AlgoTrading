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

class e9_shark_32_pattern_strategy(Strategy):
    """E9 Shark 32 Pattern trading rules."""

    def __init__(self):
        super(e9_shark_32_pattern_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["StopLossLong"] = self.Param("StopLossLong", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossLong", "StopLossLong threshold.", "Parameters")
        self._settings["StopLossShort"] = self.Param("StopLossShort", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossShort", "StopLossShort threshold.", "Parameters")
        self._settings["TargetMultiplier"] = self.Param("TargetMultiplier", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("TargetMultiplier", "TargetMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._bars = []; self._target = Decimal(0)
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def StopLossLong(self):
        return self._settings["StopLossLong"].Value

    @StopLossLong.setter
    def StopLossLong(self, value):
        self._settings["StopLossLong"].Value = value

    @property
    def StopLossShort(self):
        return self._settings["StopLossShort"].Value

    @StopLossShort.setter
    def StopLossShort(self, value):
        self._settings["StopLossShort"].Value = value

    @property
    def TargetMultiplier(self):
        return self._settings["TargetMultiplier"].Value

    @TargetMultiplier.setter
    def TargetMultiplier(self, value):
        self._settings["TargetMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(e9_shark_32_pattern_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._bars = []; self._target = Decimal(0)
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.StopLossLong, self.StopLossShort, self.TargetMultiplier) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(e9_shark_32_pattern_strategy, self).OnStarted2(time)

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
        self._bars.append(candle)
        if len(self._bars) > 4: self._bars.pop(0)
        if not self._can_trade(): return
        if self.Position != 0 and (self._risk(candle.ClosePrice, self._entry_price * (self.StopLossLong if self.Position > 0 else self.StopLossShort) / Decimal(100), Decimal(0), Decimal(0)) or self.Position > 0 and candle.ClosePrice >= self._target or self.Position < 0 and candle.ClosePrice <= self._target): self._move_to(Decimal(0)); return
        if len(self._bars) < 4 or self.Position != 0: return
        first, second, third = self._bars[:3]
        if second.HighPrice >= first.HighPrice or second.LowPrice <= first.LowPrice or third.HighPrice >= second.HighPrice or third.LowPrice <= second.LowPrice: return
        price_range = first.HighPrice - first.LowPrice
        if candle.ClosePrice > first.HighPrice: self._target = first.HighPrice + price_range * self.TargetMultiplier; self._move_to(self.Volume)
        elif candle.ClosePrice < first.LowPrice: self._target = first.LowPrice - price_range * self.TargetMultiplier; self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _track_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position): self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position): self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        if current != 0 and (Math.Sign(current) != Math.Sign(self._filled_position) or Math.Abs(current) > Math.Abs(self._filled_position)): self._best_price = self._entry_price
        self._filled_position = current

    def _risk(self, price, stop_distance, profit_distance, trailing_distance):
        if self.Position == 0: return False
        direction = Math.Sign(self.Position)
        self._best_price = max(self._best_price, price) if direction > 0 else min(self._best_price, price)
        return (stop_distance > 0 and (price - self._entry_price) * direction <= -stop_distance or profit_distance > 0 and (price - self._entry_price) * direction >= profit_distance or trailing_distance > 0 and (self._best_price - price) * direction >= trailing_distance)

    def CreateClone(self):
        return e9_shark_32_pattern_strategy()
