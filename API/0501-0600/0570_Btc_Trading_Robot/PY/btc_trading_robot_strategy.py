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


class btc_trading_robot_strategy(Strategy):
    def __init__(self):
        super(btc_trading_robot_strategy, self).__init__()
        self._pStopLossPercent = self.Param("StopLossPercent", 3.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pTakeProfitPercent = self.Param("TakeProfitPercent", 5.0).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBarsN = self.Param("BarsN", 20).SetDisplay("Bars N", "Bars N", "Strategy")
        self._pTrailingPercent = self.Param("TrailingPercent", 2.0).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy")
        self._pStartHour = self.Param("StartHour", 0).SetDisplay("Start Hour", "Start Hour", "Strategy")
        self._pEndHour = self.Param("EndHour", 24).SetDisplay("End Hour", "End Hour", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def TakeProfitPercent(self):
        return float(self._pTakeProfitPercent.Value)

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._pTakeProfitPercent.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BarsN(self):
        return int(self._pBarsN.Value)

    @BarsN.setter
    def BarsN(self, value):
        self._pBarsN.Value = value

    @property
    def TrailingPercent(self):
        return float(self._pTrailingPercent.Value)

    @TrailingPercent.setter
    def TrailingPercent(self, value):
        self._pTrailingPercent.Value = value

    @property
    def StartHour(self):
        return int(self._pStartHour.Value)

    @StartHour.setter
    def StartHour(self, value):
        self._pStartHour.Value = value

    @property
    def EndHour(self):
        return int(self._pEndHour.Value)

    @EndHour.setter
    def EndHour(self, value):
        self._pEndHour.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._peak = 0.0
        self._range = []

    def OnReseted(self):
        super(btc_trading_robot_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(btc_trading_robot_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.BarsN < 1 or not 0 <= self.StartHour <= 23 or not 1 <= self.EndHour <= 24 or self.StartHour == self.EndHour or min(self.StopLossPercent, self.TakeProfitPercent, self.TrailingPercent) <= 0:
            raise InvalidOperationException("Invalid channel, session, or protection parameters.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

    def _record_fill(self, subscription, fill):
        change = fill.Trade.TradeVolume if fill.Order.Side == Sides.Buy else Decimal.Negate(fill.Trade.TradeVolume)
        before = float(self._fill_position)
        signed = float(change)
        if before == 0 or before * signed > 0:
            self._entry_price = (self._entry_price * abs(before) + float(fill.Trade.TradePrice) * abs(signed)) / (abs(before) + abs(signed))
        elif abs(signed) > abs(before):
            self._entry_price = float(fill.Trade.TradePrice)
        self._fill_position = Decimal.Add(self._fill_position, change)
        if self._fill_position == 0:
            self._entry_price = 0.0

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
        has_range = len(self._range) == self.BarsN
        upper = max(value[0] for value in self._range) if has_range else 0.0
        lower = min(value[1] for value in self._range) if has_range else 0.0
        self._range.append((float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._range) > self.BarsN:
            self._range.pop(0)
        if not has_range:
            return
        hour = candle.OpenTime.Hour
        in_session = self.StartHour <= hour < self.EndHour if self.StartHour < self.EndHour else hour >= self.StartHour or hour < self.EndHour
        is_buy = in_session and float(candle.ClosePrice) > upper
        is_sell = in_session and float(candle.ClosePrice) < lower
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        elif self.Position < 0:
            self._peak = min(self._peak, price)
        target = None
        if self.Position > 0 and (price <= self._entry_price * (1.0 - self.StopLossPercent / 100.0) or price >= self._entry_price * (1.0 + self.TakeProfitPercent / 100.0) or price <= self._peak * (1.0 - self.TrailingPercent / 100.0) or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (price >= self._entry_price * (1.0 + self.StopLossPercent / 100.0) or price <= self._entry_price * (1.0 - self.TakeProfitPercent / 100.0) or price >= self._peak * (1.0 + self.TrailingPercent / 100.0) or is_buy):
            target = Decimal.Zero
        if is_buy and self.Position <= 0:
            target = self.Volume
        elif is_sell and self.Position >= 0:
            target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._peak = price

    def CreateClone(self):
        return btc_trading_robot_strategy()
