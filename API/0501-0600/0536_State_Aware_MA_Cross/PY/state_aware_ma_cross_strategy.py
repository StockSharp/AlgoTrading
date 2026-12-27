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


class state_aware_ma_cross_strategy(Strategy):
    def __init__(self):
        super(state_aware_ma_cross_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pFastLength = self.Param("FastLength", 15).SetDisplay("Fast Length", "Fast Length", "Strategy")
        self._pSlowLength = self.Param("SlowLength", 45).SetDisplay("Slow Length", "Slow Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 350).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pBaseLength = self.Param("BaseLength", 100).SetDisplay("Base Length", "Base Length", "Strategy")
        self._pRetraceFastLength = self.Param("RetraceFastLength", 10).SetDisplay("Retrace Fast Length", "Retrace Fast Length", "Strategy")
        self._pRetraceSlowLength = self.Param("RetraceSlowLength", 30).SetDisplay("Retrace Slow Length", "Retrace Slow Length", "Strategy")
        self._pCounterFastLength = self.Param("CounterFastLength", 20).SetDisplay("Counter Fast Length", "Counter Fast Length", "Strategy")
        self._pCounterSlowLength = self.Param("CounterSlowLength", 60).SetDisplay("Counter Slow Length", "Counter Slow Length", "Strategy")
        self._pBearFastLength = self.Param("BearFastLength", 30).SetDisplay("Bear Fast Length", "Bear Fast Length", "Strategy")
        self._pBearSlowLength = self.Param("BearSlowLength", 90).SetDisplay("Bear Slow Length", "Bear Slow Length", "Strategy")
        self._pSlopeLookback = self.Param("SlopeLookback", 5).SetDisplay("Slope Lookback", "Slope Lookback", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def FastLength(self):
        return int(self._pFastLength.Value)

    @FastLength.setter
    def FastLength(self, value):
        self._pFastLength.Value = value

    @property
    def SlowLength(self):
        return int(self._pSlowLength.Value)

    @SlowLength.setter
    def SlowLength(self, value):
        self._pSlowLength.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def BaseLength(self):
        return int(self._pBaseLength.Value)

    @BaseLength.setter
    def BaseLength(self, value):
        self._pBaseLength.Value = value

    @property
    def RetraceFastLength(self):
        return int(self._pRetraceFastLength.Value)

    @RetraceFastLength.setter
    def RetraceFastLength(self, value):
        self._pRetraceFastLength.Value = value

    @property
    def RetraceSlowLength(self):
        return int(self._pRetraceSlowLength.Value)

    @RetraceSlowLength.setter
    def RetraceSlowLength(self, value):
        self._pRetraceSlowLength.Value = value

    @property
    def CounterFastLength(self):
        return int(self._pCounterFastLength.Value)

    @CounterFastLength.setter
    def CounterFastLength(self, value):
        self._pCounterFastLength.Value = value

    @property
    def CounterSlowLength(self):
        return int(self._pCounterSlowLength.Value)

    @CounterSlowLength.setter
    def CounterSlowLength(self, value):
        self._pCounterSlowLength.Value = value

    @property
    def BearFastLength(self):
        return int(self._pBearFastLength.Value)

    @BearFastLength.setter
    def BearFastLength(self, value):
        self._pBearFastLength.Value = value

    @property
    def BearSlowLength(self):
        return int(self._pBearSlowLength.Value)

    @BearSlowLength.setter
    def BearSlowLength(self, value):
        self._pBearSlowLength.Value = value

    @property
    def SlopeLookback(self):
        return int(self._pSlopeLookback.Value)

    @SlopeLookback.setter
    def SlopeLookback(self, value):
        self._pSlopeLookback.Value = value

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
        self._basis_values = []
        self._previous_difference = [None] * 4

    def OnReseted(self):
        super(state_aware_ma_cross_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(state_aware_ma_cross_strategy, self).OnStarted2(time)
        self._reset_state()
        self._basis = ExponentialMovingAverage()
        self._basis.Length = self.BaseLength
        self._fast = []
        self._slow = []
        for length in (self.FastLength, self.RetraceFastLength, self.CounterFastLength, self.BearFastLength):
            indicator = ExponentialMovingAverage()
            indicator.Length = length
            self._fast.append(indicator)
        for length in (self.SlowLength, self.RetraceSlowLength, self.CounterSlowLength, self.BearSlowLength):
            indicator = ExponentialMovingAverage()
            indicator.Length = length
            self._slow.append(indicator)
        if self.SlopeLookback < 1:
            raise InvalidOperationException("A positive slope lookback is required.")
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._basis)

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
        self._bar_index += 1
        basis = self._candle_value(self._basis, candle)
        previous_basis = None
        if self._basis.IsFormed:
            self._basis_values.append(basis)
            if len(self._basis_values) > self.SlopeLookback:
                previous_basis = self._basis_values.pop(0)
        previous = self._previous_difference[:]
        differences = []
        for index in range(4):
            difference = self._candle_value(self._fast[index], candle) - self._candle_value(self._slow[index], candle)
            differences.append(difference)
            self._previous_difference[index] = difference if self._fast[index].IsFormed and self._slow[index].IsFormed else None
        if previous_basis is None:
            return
        regime = (0 if float(candle.ClosePrice) >= basis else 1) if basis > previous_basis else (2 if float(candle.ClosePrice) >= basis else 3)
        if previous[regime] is None:
            return
        is_buy = previous[regime] <= 0 and differences[regime] > 0
        is_sell = False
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
        if self.Position > 0 and (previous[regime] >= 0 and differences[regime] < 0 or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (False or expired or is_buy):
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

            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return state_aware_ma_cross_strategy()
