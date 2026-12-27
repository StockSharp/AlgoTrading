import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class anands_strategy(Strategy):
    def __init__(self):
        super(anands_strategy, self).__init__()
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pIsBreakoutStopEnabled = self.Param("IsBreakoutStopEnabled", False).SetDisplay("Is Breakout Stop Enabled", "Is Breakout Stop Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def IsBreakoutStopEnabled(self):
        return self._pIsBreakoutStopEnabled.Value

    @IsBreakoutStopEnabled.setter
    def IsBreakoutStopEnabled(self, value):
        self._pIsBreakoutStopEnabled.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._bar_index = -1
        self._entry_index = -1
        self._peak = 0.0
        self._days = []
        self._day = DateTime.MinValue
        self._day_high = self._day_low = self._day_close = 0.0
        self._entry_low = self._entry_high = 0.0
        self._day_count = self._expected_bars = 0
        self._previous = None

    def OnReseted(self):
        super(anands_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(anands_strategy, self).OnStarted2(time)
        self._reset_state()
        frame = self.CandleType.Arg
        if TimeSpan.FromDays(1).Ticks % frame.Ticks:
            raise InvalidOperationException("The candle frame must divide a UTC day exactly.")
        self._expected_bars = int(TimeSpan.FromDays(1).Ticks // frame.Ticks)
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

    def _record_pending(self, order):
        self._pending_order = order

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _apply_target(self, target):
        if not isinstance(target, Decimal):
            target = Decimal(target)
        delta = Decimal.Subtract(target, self.Position)
        if delta > 0:
            self._pending_order = self.BuyMarket(delta)
        elif delta < 0:
            self._pending_order = self.SellMarket(Decimal.Negate(delta))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        date = candle.OpenTime.Date
        if date != self._day:
            if self._day_count == self._expected_bars:
                self._days.append((self._day_high, self._day_low, self._day_close))
                if len(self._days) > 2:
                    self._days.pop(0)
            self._day = date
            self._day_count = 0
        self._day_high = float(candle.HighPrice) if self._day_count == 0 else max(self._day_high, float(candle.HighPrice))
        self._day_low = float(candle.LowPrice) if self._day_count == 0 else min(self._day_low, float(candle.LowPrice))
        self._day_close = float(candle.ClosePrice)
        self._day_count += 1
        previous = self._previous
        self._previous = (float(candle.HighPrice), float(candle.LowPrice))
        if len(self._days) < 2 or previous is None:
            return
        bias = 1 if self._days[1][2] > self._days[0][0] else -1 if self._days[1][2] < self._days[0][1] else 0
        is_buy = bias > 0 and float(candle.ClosePrice) > previous[0]
        is_sell = bias < 0 and float(candle.ClosePrice) < previous[1]
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        expired = False
        target = None
        if self.Position > 0 and (self.IsBreakoutStopEnabled and price <= self._entry_low or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (self.IsBreakoutStopEnabled and price >= self._entry_high or expired or is_buy):
            target = Decimal.Zero
        if can_enter:
            if is_buy and self.Position <= 0:
                target = self.Volume
            elif is_sell and self.Position >= 0:
                target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._entry_index = self._bar_index
                self._peak = price
                self._entry_low = float(candle.LowPrice)
                self._entry_high = float(candle.HighPrice)
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return anands_strategy()
