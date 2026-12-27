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

class daily_breakout_daily_shadow_strategy(Strategy):
    """Daily Breakout Daily Shadow Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(daily_breakout_daily_shadow_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_open = self._previous_close = self._next_target = None
        self.OwnTradeReceived += self._finish_daily_exit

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
        super(daily_breakout_daily_shadow_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_open = self._previous_close = self._next_target = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.CandleType.Arg != TimeSpan.FromDays(1):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(daily_breakout_daily_shadow_strategy, self).OnStarted2(time)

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
        old_open, old_close = self._previous_open, self._previous_close; self._previous_open = candle.OpenPrice; self._previous_close = candle.ClosePrice
        if old_open is None or old_close is None or not self._can_trade(): return
        high, low = max(old_open, old_close), min(old_open, old_close)
        target = self.Volume if candle.OpenPrice < high and candle.ClosePrice > high else -self.Volume if candle.OpenPrice > low and candle.ClosePrice < low else Decimal(0)
        if self.Position != 0:
            self._next_target = target; self._move_to(Decimal(0))
        else: self._move_to(target)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _finish_daily_exit(self, subscription, trade):
        if self.Position != 0 or self._next_target is None: return
        target = self._next_target; self._next_target = None
        if target != 0: self._move_to(target)

    def CreateClone(self):
        return daily_breakout_daily_shadow_strategy()
