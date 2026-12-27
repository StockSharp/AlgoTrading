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


class alma_optimized_strategy(Strategy):
    def __init__(self):
        super(alma_optimized_strategy, self).__init__()
        self._pAlmaLength = self.Param("AlmaLength", 9).SetDisplay("Alma Length", "Alma Length", "Strategy")
        self._pEmaLength = self.Param("EmaLength", 72).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 7).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pFastEmaLength = self.Param("FastEmaLength", 20).SetDisplay("Fast Ema Length", "Fast Ema Length", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pAdxLength = self.Param("AdxLength", 10).SetDisplay("Adx Length", "Adx Length", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pBbLength = self.Param("BbLength", 20).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pBbMultiplier = self.Param("BbMultiplier", 3.0).SetDisplay("Bb Multiplier", "Bb Multiplier", "Strategy")
        self._pMinimumAtr = self.Param("MinimumAtr", 0.005).SetDisplay("Minimum Atr", "Minimum Atr", "Strategy")
        self._pAdxLevel = self.Param("AdxLevel", 30.0).SetDisplay("Adx Level", "Adx Level", "Strategy")
        self._pStopAtrMultiplier = self.Param("StopAtrMultiplier", 5.0).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy")
        self._pTakeAtrMultiplier = self.Param("TakeAtrMultiplier", 4.0).SetDisplay("Take Atr Multiplier", "Take Atr Multiplier", "Strategy")
        self._pExitBars = self.Param("ExitBars", 0).SetDisplay("Exit Bars", "Exit Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def AlmaLength(self):
        return int(self._pAlmaLength.Value)

    @AlmaLength.setter
    def AlmaLength(self, value):
        self._pAlmaLength.Value = value

    @property
    def EmaLength(self):
        return int(self._pEmaLength.Value)

    @EmaLength.setter
    def EmaLength(self, value):
        self._pEmaLength.Value = value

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

    @property
    def FastEmaLength(self):
        return int(self._pFastEmaLength.Value)

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._pFastEmaLength.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

    @property
    def AdxLength(self):
        return int(self._pAdxLength.Value)

    @AdxLength.setter
    def AdxLength(self, value):
        self._pAdxLength.Value = value

    @property
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def BbLength(self):
        return int(self._pBbLength.Value)

    @BbLength.setter
    def BbLength(self, value):
        self._pBbLength.Value = value

    @property
    def BbMultiplier(self):
        return float(self._pBbMultiplier.Value)

    @BbMultiplier.setter
    def BbMultiplier(self, value):
        self._pBbMultiplier.Value = value

    @property
    def MinimumAtr(self):
        return float(self._pMinimumAtr.Value)

    @MinimumAtr.setter
    def MinimumAtr(self, value):
        self._pMinimumAtr.Value = value

    @property
    def AdxLevel(self):
        return float(self._pAdxLevel.Value)

    @AdxLevel.setter
    def AdxLevel(self, value):
        self._pAdxLevel.Value = value

    @property
    def StopAtrMultiplier(self):
        return float(self._pStopAtrMultiplier.Value)

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._pStopAtrMultiplier.Value = value

    @property
    def TakeAtrMultiplier(self):
        return float(self._pTakeAtrMultiplier.Value)

    @TakeAtrMultiplier.setter
    def TakeAtrMultiplier(self, value):
        self._pTakeAtrMultiplier.Value = value

    @property
    def ExitBars(self):
        return int(self._pExitBars.Value)

    @ExitBars.setter
    def ExitBars(self, value):
        self._pExitBars.Value = value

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
        self._entry_atr = 0.0
        self._alma_prices = []
        self._alma_weights = []

    def OnReseted(self):
        super(alma_optimized_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(alma_optimized_strategy, self).OnStarted2(time)
        self._reset_state()
        import math
        center = 0.65 * (self.AlmaLength - 1)
        width = self.AlmaLength / 6.0
        self._alma_weights = [math.exp(-(index - center) ** 2 / (2.0 * width * width)) for index in range(self.AlmaLength)]
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength

        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(area, self._fast)
            self._plot(self.CreateChartArea(), self._rsi)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        self._alma_prices.append(float(candle.ClosePrice))
        if len(self._alma_prices) > self.AlmaLength:
            self._alma_prices.pop(0)
        alma = sum(value * weight for value, weight in zip(self._alma_prices, self._alma_weights)) / sum(self._alma_weights) if len(self._alma_prices) == self.AlmaLength else 0.0
        ema = self._candle_value(self._ema, candle)
        fast = self._candle_value(self._fast, candle)
        atr = self._candle_value(self._atr, candle)
        adx_value = process_candle(self._adx, candle)
        adx = 0.0 if adx_value.MovingAverage is None else float(adx_value.MovingAverage)
        rsi = self._candle_value(self._rsi, candle)
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        previous = self._previous_difference
        self._previous_difference = float(candle.ClosePrice) - fast if self._fast.IsFormed else None
        if len(self._alma_prices) < self.AlmaLength or not self._ema.IsFormed or not self._fast.IsFormed or not self._atr.IsFormed or not self._adx.IsFormed or not self._rsi.IsFormed or not self._mean.IsFormed or not self._deviation.IsFormed:
            return
        if previous is None:
            return
        liquid = atr / float(candle.ClosePrice) > self.MinimumAtr
        is_buy = liquid and float(candle.ClosePrice) > ema and float(candle.ClosePrice) > alma and rsi > 30.0 and adx > self.AdxLevel and float(candle.ClosePrice) < mean + deviation * self.BbMultiplier
        is_sell = liquid and previous >= 0 and float(candle.ClosePrice) < fast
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
        if self.Position > 0 and (price <= self._entry_price - self._entry_atr * self.StopAtrMultiplier or price >= self._entry_price + self._entry_atr * self.TakeAtrMultiplier or self.ExitBars > 0 and self._bar_index - self._entry_index >= self.ExitBars or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (price >= self._entry_price + self._entry_atr * self.StopAtrMultiplier or price <= self._entry_price - self._entry_atr * self.TakeAtrMultiplier or self.ExitBars > 0 and self._bar_index - self._entry_index >= self.ExitBars or expired or is_buy):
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
                self._entry_atr = atr
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return alma_optimized_strategy()
