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


class baseline2_strategy(Strategy):
    def __init__(self):
        super(baseline2_strategy, self).__init__()
        self._pFastEmaLength = self.Param("FastEmaLength", 9).SetDisplay("Fast Ema Length", "Fast Ema Length", "Strategy")
        self._pSlowEmaLength = self.Param("SlowEmaLength", 21).SetDisplay("Slow Ema Length", "Slow Ema Length", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 350).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSupportLength = self.Param("SupportLength", 20).SetDisplay("Support Length", "Support Length", "Strategy")
        self._pVolumeLength = self.Param("VolumeLength", 20).SetDisplay("Volume Length", "Volume Length", "Strategy")
        self._pAdxLength = self.Param("AdxLength", 14).SetDisplay("Adx Length", "Adx Length", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pStopAtrMultiplier = self.Param("StopAtrMultiplier", 1.5).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy")
        self._pTakeAtrMultiplier = self.Param("TakeAtrMultiplier", 3.0).SetDisplay("Take Atr Multiplier", "Take Atr Multiplier", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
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
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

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
    def SupportLength(self):
        return int(self._pSupportLength.Value)

    @SupportLength.setter
    def SupportLength(self, value):
        self._pSupportLength.Value = value

    @property
    def VolumeLength(self):
        return int(self._pVolumeLength.Value)

    @VolumeLength.setter
    def VolumeLength(self, value):
        self._pVolumeLength.Value = value

    @property
    def AdxLength(self):
        return int(self._pAdxLength.Value)

    @AdxLength.setter
    def AdxLength(self, value):
        self._pAdxLength.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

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
        self._range = []
        self._entry_atr = 0.0

    def OnReseted(self):
        super(baseline2_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(baseline2_strategy, self).OnStarted2(time)
        self._reset_state()
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        self._volume = SimpleMovingAverage()
        self._volume.Length = self.VolumeLength
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxLength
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
        rsi = self._candle_value(self._rsi, candle)
        volume = self._number_value(self._volume, float(candle.TotalVolume), candle.OpenTime)
        adx_value = process_candle(self._adx, candle)
        adx = 0.0 if adx_value.MovingAverage is None else float(adx_value.MovingAverage)
        atr = self._candle_value(self._atr, candle)
        has_range = len(self._range) == self.SupportLength
        resistance = max(value[0] for value in self._range) if has_range else float('inf')
        support = min(value[1] for value in self._range) if has_range else float('-inf')
        self._range.append((float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._range) > self.SupportLength:
            self._range.pop(0)
        if not self._fast.IsFormed or not self._slow.IsFormed or not self._rsi.IsFormed or not self._volume.IsFormed or not self._adx.IsFormed or not self._atr.IsFormed:
            return
        if not has_range:
            return
        active = float(candle.TotalVolume) > volume and adx > 15.0
        is_buy = active and float(candle.LowPrice) <= support and fast > slow and rsi > 50.0
        is_sell = active and float(candle.HighPrice) >= resistance and fast < slow and rsi < 45.0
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
        if self.Position > 0 and (price <= self._entry_price - self._entry_atr * self.StopAtrMultiplier or price >= self._entry_price + self._entry_atr * self.TakeAtrMultiplier or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (price >= self._entry_price + self._entry_atr * self.StopAtrMultiplier or price <= self._entry_price - self._entry_atr * self.TakeAtrMultiplier or expired or is_buy):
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
        return baseline2_strategy()
