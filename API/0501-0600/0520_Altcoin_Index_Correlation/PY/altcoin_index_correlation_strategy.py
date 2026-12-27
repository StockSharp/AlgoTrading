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


class altcoin_index_correlation_strategy(Strategy):
    def __init__(self):
        super(altcoin_index_correlation_strategy, self).__init__()
        self._pFastEmaLength = self.Param("FastEmaLength", 47).SetDisplay("Fast Ema Length", "Fast Ema Length", "Strategy")
        self._pSlowEmaLength = self.Param("SlowEmaLength", 50).SetDisplay("Slow Ema Length", "Slow Ema Length", "Strategy")
        self._pIndexFastEmaLength = self.Param("IndexFastEmaLength", 47).SetDisplay("Index Fast Ema Length", "Index Fast Ema Length", "Strategy")
        self._pIndexSlowEmaLength = self.Param("IndexSlowEmaLength", 50).SetDisplay("Index Slow Ema Length", "Index Slow Ema Length", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pIsIndexReferenceSkipped = self.Param("IsIndexReferenceSkipped", False).SetDisplay("Is Index Reference Skipped", "Is Index Reference Skipped", "Strategy")
        self._pIsInverseSignal = self.Param("IsInverseSignal", False).SetDisplay("Is Inverse Signal", "Is Inverse Signal", "Strategy")
        self._pIndexSecurity = self.Param[Security]("IndexSecurity", None).SetDisplay("Index Security", "Index Security", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def FastEmaLength(self):
        return int(self._pFastEmaLength.Value)

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._pFastEmaLength.Value = value

    @property
    def SlowEmaLength(self):
        return int(self._pSlowEmaLength.Value)

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._pSlowEmaLength.Value = value

    @property
    def IndexFastEmaLength(self):
        return int(self._pIndexFastEmaLength.Value)

    @IndexFastEmaLength.setter
    def IndexFastEmaLength(self, value):
        self._pIndexFastEmaLength.Value = value

    @property
    def IndexSlowEmaLength(self):
        return int(self._pIndexSlowEmaLength.Value)

    @IndexSlowEmaLength.setter
    def IndexSlowEmaLength(self, value):
        self._pIndexSlowEmaLength.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def IsIndexReferenceSkipped(self):
        return self._pIsIndexReferenceSkipped.Value

    @IsIndexReferenceSkipped.setter
    def IsIndexReferenceSkipped(self, value):
        self._pIsIndexReferenceSkipped.Value = value

    @property
    def IsInverseSignal(self):
        return self._pIsInverseSignal.Value

    @IsInverseSignal.setter
    def IsInverseSignal(self, value):
        self._pIsInverseSignal.Value = value

    @property
    def IndexSecurity(self):
        return self._pIndexSecurity.Value

    @IndexSecurity.setter
    def IndexSecurity(self, value):
        self._pIndexSecurity.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)] if self.IsIndexReferenceSkipped or self.IndexSecurity is None else [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.IndexSecurity, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._main_time = self._index_time = DateTime.MinValue
        self._main_fast_value = self._main_slow_value = 0.0
        self._index_fast_value = self._index_slow_value = 0.0

    def OnReseted(self):
        super(altcoin_index_correlation_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(altcoin_index_correlation_strategy, self).OnStarted2(time)
        self._reset_state()
        if not self.IsIndexReferenceSkipped and (self.IndexSecurity is None or self.IndexSecurity.Id == self.Security.Id):
            raise InvalidOperationException("A distinct reference security is required unless index confirmation is explicitly skipped.")
        self._main_fast = ExponentialMovingAverage()
        self._main_fast.Length = self.FastEmaLength
        self._main_slow = ExponentialMovingAverage()
        self._main_slow.Length = self.SlowEmaLength
        self._index_fast = ExponentialMovingAverage()
        self._index_fast.Length = self.IndexFastEmaLength
        self._index_slow = ExponentialMovingAverage()
        self._index_slow.Length = self.IndexSlowEmaLength
        if not self.IsIndexReferenceSkipped:
            self.SubscribeCandles(self.CandleType, True, self.IndexSecurity).Bind(self._process_index_candle).Start()
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._main_fast)
            self._plot(area, self._main_slow)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._main_fast_value = self._candle_value(self._main_fast, candle)
        self._main_slow_value = self._candle_value(self._main_slow, candle)
        self._main_time = candle.OpenTime
        self._try_trade()

    def _process_index_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._index_time:
            return
        self._index_fast_value = self._candle_value(self._index_fast, candle)
        self._index_slow_value = self._candle_value(self._index_slow, candle)
        self._index_time = candle.OpenTime
        self._try_trade()

    def _try_trade(self):
        if not self._can_trade or not self._main_fast.IsFormed or not self._main_slow.IsFormed:
            return
        if not self.IsIndexReferenceSkipped and (not self._index_fast.IsFormed or not self._index_slow.IsFormed or self._index_time != self._main_time):
            return
        main = self._main_fast_value - self._main_slow_value
        direction = 1 if main > 0 else -1 if main < 0 else 0
        if self.IsIndexReferenceSkipped:
            reference = direction
        else:
            difference = self._index_fast_value - self._index_slow_value
            reference = (1 if difference > 0 else -1 if difference < 0 else 0) * (-1 if self.IsInverseSignal else 1)
        if direction and direction == reference:
            target = self.Volume if direction > 0 else Decimal.Negate(self.Volume)
            if target != self.Position:
                self._apply_target(target)

    def CreateClone(self):
        return altcoin_index_correlation_strategy()
