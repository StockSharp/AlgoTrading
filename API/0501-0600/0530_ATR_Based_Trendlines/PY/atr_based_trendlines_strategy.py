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


class atr_based_trendlines_strategy(Strategy):
    def __init__(self):
        super(atr_based_trendlines_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pLookbackLength = self.Param("LookbackLength", 30).SetDisplay("Lookback Length", "Lookback Length", "Strategy")
        self._pAtrPercent = self.Param("AtrPercent", 1.0).SetDisplay("Atr Percent", "Atr Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 350).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pIsWicksEnabled = self.Param("IsWicksEnabled", True).SetDisplay("Is Wicks Enabled", "Is Wicks Enabled", "Strategy")
        self._pPivotLength = self.Param("PivotLength", 3).SetDisplay("Pivot Length", "Pivot Length", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def LookbackLength(self):
        return int(self._pLookbackLength.Value)

    @LookbackLength.setter
    def LookbackLength(self, value):
        self._pLookbackLength.Value = value

    @property
    def AtrPercent(self):
        return float(self._pAtrPercent.Value)

    @AtrPercent.setter
    def AtrPercent(self, value):
        self._pAtrPercent.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def IsWicksEnabled(self):
        return self._pIsWicksEnabled.Value

    @IsWicksEnabled.setter
    def IsWicksEnabled(self, value):
        self._pIsWicksEnabled.Value = value

    @property
    def PivotLength(self):
        return int(self._pPivotLength.Value)

    @PivotLength.setter
    def PivotLength(self, value):
        self._pPivotLength.Value = value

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
        self._pivots = []
        self._resistance = self._support = self._previous_close = None
        self._resistance_slope = self._support_slope = 0.0
        self._resistance_index = self._support_index = 0
        self._resistance_confirmed = self._support_confirmed = -1

    def OnReseted(self):
        super(atr_based_trendlines_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(atr_based_trendlines_strategy, self).OnStarted2(time)
        self._reset_state()
        self._atr = AverageTrueRange()
        self._atr.Length = self.LookbackLength
        if self.PivotLength < 1 or self.AtrPercent <= 0:
            raise InvalidOperationException("A positive pivot radius and ATR slope multiplier are required.")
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

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        atr = self._candle_value(self._atr, candle)
        previous_close = self._previous_close
        self._previous_close = float(candle.ClosePrice)
        high = float(candle.HighPrice if self.IsWicksEnabled else max(candle.OpenPrice, candle.ClosePrice))
        low = float(candle.LowPrice if self.IsWicksEnabled else min(candle.OpenPrice, candle.ClosePrice))
        self._pivots.append((self._bar_index, high, low, atr if self._atr.IsFormed else None))
        if len(self._pivots) > self.PivotLength * 2 + 1:
            self._pivots.pop(0)
        if len(self._pivots) == self.PivotLength * 2 + 1:
            pivot = self._pivots[self.PivotLength]
            around = [bar for j, bar in enumerate(self._pivots) if j != self.PivotLength]
            if pivot[3] is not None:
                if all(pivot[1] > bar[1] for bar in around):
                    self._resistance, self._resistance_index = pivot[1], pivot[0]
                    self._resistance_slope = pivot[3] * self.AtrPercent / self.LookbackLength
                    self._resistance_confirmed = self._bar_index
                if all(pivot[2] < bar[2] for bar in around):
                    self._support, self._support_index = pivot[2], pivot[0]
                    self._support_slope = pivot[3] * self.AtrPercent / self.LookbackLength
                    self._support_confirmed = self._bar_index
        if not self._atr.IsFormed:
            return

        is_buy = self._resistance is not None and previous_close is not None and self._bar_index > self._resistance_confirmed and previous_close <= self._resistance - self._resistance_slope * (self._bar_index - 1 - self._resistance_index) and float(candle.ClosePrice) > self._resistance - self._resistance_slope * (self._bar_index - self._resistance_index)
        is_sell = self._support is not None and previous_close is not None and self._bar_index > self._support_confirmed and previous_close >= self._support + self._support_slope * (self._bar_index - 1 - self._support_index) and float(candle.ClosePrice) < self._support + self._support_slope * (self._bar_index - self._support_index)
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
        return atr_based_trendlines_strategy()
