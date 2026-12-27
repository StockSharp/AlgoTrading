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


class advanced_ema_cross_strategy(Strategy):
    def __init__(self):
        super(advanced_ema_cross_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pEmaShortLength = self.Param("EmaShortLength", 8).SetDisplay("Ema Short Length", "Ema Short Length", "Strategy")
        self._pEmaLongLength = self.Param("EmaLongLength", 20).SetDisplay("Ema Long Length", "Ema Long Length", "Strategy")
        self._pAdxPeriod = self.Param("AdxPeriod", 14).SetDisplay("Adx Period", "Adx Period", "Strategy")
        self._pAdxHighLevel = self.Param("AdxHighLevel", 20.0).SetDisplay("Adx High Level", "Adx High Level", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pSupertrendLength = self.Param("SupertrendLength", 10).SetDisplay("Supertrend Length", "Supertrend Length", "Strategy")
        self._pSupertrendMultiplier = self.Param("SupertrendMultiplier", 3.0).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy")
        self._pRegimeEmaLength = self.Param("RegimeEmaLength", 50).SetDisplay("Regime Ema Length", "Regime Ema Length", "Strategy")
        self._pBullAtrThreshold = self.Param("BullAtrThreshold", 0.1).SetDisplay("Bull Atr Threshold", "Bull Atr Threshold", "Strategy")
        self._pBearAtrThreshold = self.Param("BearAtrThreshold", 0.2).SetDisplay("Bear Atr Threshold", "Bear Atr Threshold", "Strategy")
        self._pMinimumHoldBars = self.Param("MinimumHoldBars", 3).SetDisplay("Minimum Hold Bars", "Minimum Hold Bars", "Strategy")
        self._pBullStopPercent = self.Param("BullStopPercent", 1.0).SetDisplay("Bull Stop Percent", "Bull Stop Percent", "Strategy")
        self._pBullTakePercent = self.Param("BullTakePercent", 2.0).SetDisplay("Bull Take Percent", "Bull Take Percent", "Strategy")
        self._pBearStopPercent = self.Param("BearStopPercent", 2.0).SetDisplay("Bear Stop Percent", "Bear Stop Percent", "Strategy")
        self._pBearTakePercent = self.Param("BearTakePercent", 3.0).SetDisplay("Bear Take Percent", "Bear Take Percent", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def EmaShortLength(self):
        return int(self._pEmaShortLength.Value)

    @EmaShortLength.setter
    def EmaShortLength(self, value):
        self._pEmaShortLength.Value = value

    @property
    def EmaLongLength(self):
        return int(self._pEmaLongLength.Value)

    @EmaLongLength.setter
    def EmaLongLength(self, value):
        self._pEmaLongLength.Value = value

    @property
    def AdxPeriod(self):
        return int(self._pAdxPeriod.Value)

    @AdxPeriod.setter
    def AdxPeriod(self, value):
        self._pAdxPeriod.Value = value

    @property
    def AdxHighLevel(self):
        return float(self._pAdxHighLevel.Value)

    @AdxHighLevel.setter
    def AdxHighLevel(self, value):
        self._pAdxHighLevel.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

    @property
    def SupertrendLength(self):
        return int(self._pSupertrendLength.Value)

    @SupertrendLength.setter
    def SupertrendLength(self, value):
        self._pSupertrendLength.Value = value

    @property
    def SupertrendMultiplier(self):
        return float(self._pSupertrendMultiplier.Value)

    @SupertrendMultiplier.setter
    def SupertrendMultiplier(self, value):
        self._pSupertrendMultiplier.Value = value

    @property
    def RegimeEmaLength(self):
        return int(self._pRegimeEmaLength.Value)

    @RegimeEmaLength.setter
    def RegimeEmaLength(self, value):
        self._pRegimeEmaLength.Value = value

    @property
    def BullAtrThreshold(self):
        return float(self._pBullAtrThreshold.Value)

    @BullAtrThreshold.setter
    def BullAtrThreshold(self, value):
        self._pBullAtrThreshold.Value = value

    @property
    def BearAtrThreshold(self):
        return float(self._pBearAtrThreshold.Value)

    @BearAtrThreshold.setter
    def BearAtrThreshold(self, value):
        self._pBearAtrThreshold.Value = value

    @property
    def MinimumHoldBars(self):
        return int(self._pMinimumHoldBars.Value)

    @MinimumHoldBars.setter
    def MinimumHoldBars(self, value):
        self._pMinimumHoldBars.Value = value

    @property
    def BullStopPercent(self):
        return float(self._pBullStopPercent.Value)

    @BullStopPercent.setter
    def BullStopPercent(self, value):
        self._pBullStopPercent.Value = value

    @property
    def BullTakePercent(self):
        return float(self._pBullTakePercent.Value)

    @BullTakePercent.setter
    def BullTakePercent(self, value):
        self._pBullTakePercent.Value = value

    @property
    def BearStopPercent(self):
        return float(self._pBearStopPercent.Value)

    @BearStopPercent.setter
    def BearStopPercent(self, value):
        self._pBearStopPercent.Value = value

    @property
    def BearTakePercent(self):
        return float(self._pBearTakePercent.Value)

    @BearTakePercent.setter
    def BearTakePercent(self, value):
        self._pBearTakePercent.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._bar_index = -1
        self._entry_index = -1
        self._peak = 0.0
        self._previous_difference = None
        self._entry_stop = self._entry_take = 0.0

    def OnReseted(self):
        super(advanced_ema_cross_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(advanced_ema_cross_strategy, self).OnStarted2(time)
        self._reset_state()
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.EmaShortLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.EmaLongLength
        self._regime = ExponentialMovingAverage()
        self._regime.Length = self.RegimeEmaLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxPeriod
        self._trend = SuperTrend()
        self._trend.Length = self.SupertrendLength
        self._trend.Multiplier = Decimal(self.SupertrendMultiplier)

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
            self._plot(area, self._regime)
            self._plot(area, self._trend)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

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
        regime = self._candle_value(self._regime, candle)
        atr = self._candle_value(self._atr, candle)
        adx_value = process_candle(self._adx, candle)
        adx = 0.0 if adx_value.MovingAverage is None else float(adx_value.MovingAverage)
        trend = self._candle_value(self._trend, candle)
        previous = self._previous_difference
        self._previous_difference = fast - slow if self._slow.IsFormed else None
        if not self._fast.IsFormed or not self._slow.IsFormed or not self._regime.IsFormed or not self._atr.IsFormed or not self._adx.IsFormed or not self._trend.IsFormed:
            return
        if previous is None:
            return
        is_bull = float(candle.ClosePrice) >= regime
        is_buy = previous <= 0 and fast > slow and float(candle.ClosePrice) > trend and atr / float(candle.ClosePrice) * 100.0 > (self.BullAtrThreshold if is_bull else self.BearAtrThreshold)
        is_sell = False
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        elif self.Position < 0:
            self._peak = min(self._peak, price)
        expired = False
        target = None
        if self.Position > 0 and (price <= self._entry_price * (1.0 - self._entry_stop / 100.0) or price >= self._entry_price * (1.0 + self._entry_take / 100.0) or self._bar_index - self._entry_index >= self.MinimumHoldBars and (previous >= 0 and fast < slow or adx > self.AdxHighLevel) or expired or is_sell):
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
                self._entry_stop = self.BullStopPercent if is_bull else self.BearStopPercent
                self._entry_take = self.BullTakePercent if is_bull else self.BearTakePercent
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return advanced_ema_cross_strategy()
