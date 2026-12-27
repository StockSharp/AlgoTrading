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


class ema_macd_rsi_strategy(Strategy):
    def __init__(self):
        super(ema_macd_rsi_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pFastEmaLength = self.Param("FastEmaLength", 50).SetDisplay("Fast Ema Length", "Fast Ema Length", "Strategy")
        self._pSlowEmaLength = self.Param("SlowEmaLength", 200).SetDisplay("Slow Ema Length", "Slow Ema Length", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pRsiBuyLevel = self.Param("RsiBuyLevel", 45.0).SetDisplay("Rsi Buy Level", "Rsi Buy Level", "Strategy")
        self._pRsiSellLevel = self.Param("RsiSellLevel", 55.0).SetDisplay("Rsi Sell Level", "Rsi Sell Level", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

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
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def RsiBuyLevel(self):
        return float(self._pRsiBuyLevel.Value)

    @RsiBuyLevel.setter
    def RsiBuyLevel(self, value):
        self._pRsiBuyLevel.Value = value

    @property
    def RsiSellLevel(self):
        return float(self._pRsiSellLevel.Value)

    @RsiSellLevel.setter
    def RsiSellLevel(self, value):
        self._pRsiSellLevel.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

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
        self._previous_difference = None

    def OnReseted(self):
        super(ema_macd_rsi_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ema_macd_rsi_strategy, self).OnStarted2(time)
        self._reset_state()
        self._macd_fast = ExponentialMovingAverage()
        self._macd_fast.Length = 12
        self._macd_slow = ExponentialMovingAverage()
        self._macd_slow.Length = 26
        self._signal = ExponentialMovingAverage()
        self._signal.Length = 9
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)
            self._plot(self.CreateChartArea(), self._rsi)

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

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        rsi = self._candle_value(self._rsi, candle)
        macd = self._candle_value(self._macd_fast, candle) - self._candle_value(self._macd_slow, candle)
        if not self._macd_fast.IsFormed or not self._macd_slow.IsFormed:
            return
        signal = self._number_value(self._signal, macd, candle.OpenTime)
        if not self._signal.IsFormed:
            return
        previous = self._previous_difference
        difference = macd - signal
        self._previous_difference = difference
        if previous is None or not self._slow.IsFormed or not self._rsi.IsFormed:
            return
        is_buy = previous <= 0 and difference > 0 and fast > slow and rsi > self.RsiBuyLevel and rsi < 70.0
        is_sell = previous >= 0 and difference < 0 and fast < slow and rsi < self.RsiSellLevel and rsi > 30.0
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
        if self.Position > 0 and (False or expired or is_sell):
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
        return ema_macd_rsi_strategy()
