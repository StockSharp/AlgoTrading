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


class aftershock_playbook_stock_earnings_drift_engine_strategy(Strategy):
    def __init__(self):
        super(aftershock_playbook_stock_earnings_drift_engine_strategy, self).__init__()
        self._pAtrMultiplier = self.Param("AtrMultiplier", 1.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pSurpriseThreshold = self.Param("SurpriseThreshold", 1.0).SetDisplay("Surprise Threshold", "Surprise Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

    @property
    def SurpriseThreshold(self):
        return float(self._pSurpriseThreshold.Value)

    @SurpriseThreshold.setter
    def SurpriseThreshold(self, value):
        self._pSurpriseThreshold.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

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
        self._previous = None

    def OnReseted(self):
        super(aftershock_playbook_stock_earnings_drift_engine_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(aftershock_playbook_stock_earnings_drift_engine_strategy, self).OnStarted2(time)
        self._reset_state()
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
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
        change = None if self._previous is None else float(candle.ClosePrice) - self._previous
        self._previous = float(candle.ClosePrice)
        if not self._atr.IsFormed or change is None:
            return
        is_buy = change > atr * self.SurpriseThreshold
        is_sell = change < -atr * self.SurpriseThreshold
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade or not can_enter:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        expired = False
        target = None
        if self.Position > 0 and (change < -atr * self.AtrMultiplier or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (change > atr * self.AtrMultiplier or expired or is_buy):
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
        return aftershock_playbook_stock_earnings_drift_engine_strategy()
