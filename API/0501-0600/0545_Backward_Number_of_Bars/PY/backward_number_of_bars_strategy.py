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


class backward_number_of_bars_strategy(Strategy):
    def __init__(self):
        super(backward_number_of_bars_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBarCount = self.Param("BarCount", 50).SetDisplay("Bar Count", "Bar Count", "Strategy")
        self._pAnchorTime = self.Param("AnchorTime", DateTime.MinValue).SetDisplay("Anchor Time", "Anchor Time", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BarCount(self):
        return int(self._pBarCount.Value)

    @BarCount.setter
    def BarCount(self, value):
        self._pBarCount.Value = value

    @property
    def AnchorTime(self):
        return self._pAnchorTime.Value

    @AnchorTime.setter
    def AnchorTime(self, value):
        self._pAnchorTime.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._anchor = DateTime.MinValue

    def OnReseted(self):
        super(backward_number_of_bars_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(backward_number_of_bars_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.BarCount < 1 or self.AnchorTime != DateTime.MinValue and self.AnchorTime.Kind != DateTimeKind.Utc:
            raise InvalidOperationException("A positive bar count and UTC anchor are required.")
        self._anchor = time if self.AnchorTime == DateTime.MinValue else self.AnchorTime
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
        if not self._can_trade:
            return
        start = self._anchor.Subtract(TimeSpan.FromTicks(self.BarCount * self.CandleType.Arg.Ticks))
        target = self.Volume if start <= candle.OpenTime <= self._anchor else Decimal.Zero
        if target != self.Position:
            self._apply_target(target)

    def CreateClone(self):
        return backward_number_of_bars_strategy()
