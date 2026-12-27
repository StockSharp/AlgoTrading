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


class thirty_minute_candle_strategy(Strategy):
    def __init__(self):
        super(thirty_minute_candle_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCloseBefore = self.Param("CloseBefore", TimeSpan.FromMinutes(1)).SetDisplay("Close Before", "Close Before", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def CloseBefore(self):
        return self._pCloseBefore.Value

    @CloseBefore.setter
    def CloseBefore(self, value):
        self._pCloseBefore.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.Security, DataType.TimeFrame(TimeSpan.FromMinutes(1)))]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        if getattr(self, '_timer', None) is not None:
            self._timer.Dispose()
        self._timer = None
        self._window = self._deadline = self._last_minute = DateTime.MinValue
        self._last_close = 0.0
        self._previous_close = None
        self._minute_count = 0

    def OnReseted(self):
        super(thirty_minute_candle_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(thirty_minute_candle_strategy, self).OnStarted2(time)
        self._reset_state()
        from StockSharp.Algo import MarketTimer
        frame = self.CandleType.Arg
        if frame < TimeSpan.FromMinutes(2) or frame.Ticks % TimeSpan.FromMinutes(1).Ticks or self.CloseBefore <= TimeSpan.Zero or self.CloseBefore >= frame:
            raise InvalidOperationException("A whole-minute candle frame and a positive exit lead smaller than that frame are required.")
        self.SubscribeCandles(DataType.TimeFrame(TimeSpan.FromMinutes(1))).Bind(self._process_minute).Start()
        self._timer = MarketTimer(self.Connector, self._check_exit).Interval(TimeSpan.FromSeconds(1)).Start()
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

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        pass

    def _process_minute(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_minute:
            return
        self._last_minute = candle.OpenTime
        frame = self.CandleType.Arg
        window = DateTime(candle.OpenTime.Ticks // frame.Ticks * frame.Ticks, DateTimeKind.Utc)
        is_new = window != self._window
        if is_new:
            self._previous_close = self._last_close if self._minute_count == int(frame.TotalMinutes) and self._window.Add(frame) == window else None
            self._window = window
            self._deadline = window.Add(frame).Subtract(self.CloseBefore)
            self._minute_count = 0
        self._minute_count += 1
        self._last_close = float(candle.ClosePrice)
        if is_new and candle.OpenTime == window and self._previous_close is not None and self._can_trade and self.CurrentTime < self._deadline:
            if float(candle.OpenPrice) > self._previous_close and self.Position <= 0:
                self._apply_target(self.Volume)
            elif float(candle.OpenPrice) < self._previous_close and self.Position > 0:
                self._apply_target(Decimal.Negate(self.Volume))
        self._check_exit()

    def _check_exit(self):
        if self._deadline != DateTime.MinValue and self.CurrentTime >= self._deadline and self.Position != 0 and self._can_trade:
            self._apply_target(Decimal.Zero)

    def OnStopping(self):
        if self._timer is not None:
            self._timer.Dispose()
            self._timer = None
        super(thirty_minute_candle_strategy, self).OnStopping()

    def CreateClone(self):
        return thirty_minute_candle_strategy()
