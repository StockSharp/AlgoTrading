import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class weeks52_high_strategy(Strategy):
    def __init__(self):
        super(weeks52_high_strategy, self).__init__()
        self._pHighPeriod = self.Param("HighPeriod", 50).SetDisplay("High Period", "High Period", "Strategy")
        self._pExitRatio = self.Param("ExitRatio", 0.92).SetDisplay("Exit Ratio", "Exit Ratio", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 15).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def HighPeriod(self):
        return int(self._pHighPeriod.Value)

    @HighPeriod.setter
    def HighPeriod(self, value):
        self._pHighPeriod.Value = value

    @property
    def ExitRatio(self):
        return float(self._pExitRatio.Value)

    @ExitRatio.setter
    def ExitRatio(self, value):
        self._pExitRatio.Value = value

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

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._best_close,self._previous_close,self._previous_side = 0.0,0.0,0
        self._range = []

    def OnReseted(self):
        super(weeks52_high_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(weeks52_high_strategy, self).OnStarted2(time)
        self._reset_state()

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

        formed = len(self._range) == self.HighPeriod
        high = max(b[0] for b in self._range) if formed else 0.0
        low = min(b[1] for b in self._range) if formed else 0.0
        self._range = (self._range+[(float(candle.HighPrice),float(candle.LowPrice))])[-self.HighPeriod:]
        if not formed:
            return
        close = float(candle.ClosePrice)
        position = float(self.Position)
        side = (position > 0)-(position < 0)
        if side != self._previous_side:
            self._best_close = self._previous_close if self._previous_close > 0 else close
        self._previous_side,self._previous_close = side,close
        if side != 0:
            self._best_close = max(self._best_close,close) if side > 0 else min(self._best_close,close)
        self._trade_signals(close > high,False,close < low or close <= self._best_close*self.ExitRatio,False)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        position = float(self.Position)
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            self._cooldown = self.CooldownBars
            return
        direction = 1 if buy else -1 if sell else 0
        if not cooling and direction != 0 and position == 0:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return


    def CreateClone(self):
        return weeks52_high_strategy()
