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


class ai_volume_strategy(Strategy):
    def __init__(self):
        super(ai_volume_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pPriceEmaLength = self.Param("PriceEmaLength", 50).SetDisplay("Price Ema Length", "Price Ema Length", "Strategy")
        self._pVolumeEmaLength = self.Param("VolumeEmaLength", 20).SetDisplay("Volume Ema Length", "Volume Ema Length", "Strategy")
        self._pVolumeMultiplier = self.Param("VolumeMultiplier", 2.0).SetDisplay("Volume Multiplier", "Volume Multiplier", "Strategy")
        self._pExitBars = self.Param("ExitBars", 5).SetDisplay("Exit Bars", "Exit Bars", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 15).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def PriceEmaLength(self):
        return int(self._pPriceEmaLength.Value)

    @PriceEmaLength.setter
    def PriceEmaLength(self, value):
        self._pPriceEmaLength.Value = value

    @property
    def VolumeEmaLength(self):
        return int(self._pVolumeEmaLength.Value)

    @VolumeEmaLength.setter
    def VolumeEmaLength(self, value):
        self._pVolumeEmaLength.Value = value

    @property
    def VolumeMultiplier(self):
        return float(self._pVolumeMultiplier.Value)

    @VolumeMultiplier.setter
    def VolumeMultiplier(self, value):
        self._pVolumeMultiplier.Value = value

    @property
    def ExitBars(self):
        return int(self._pExitBars.Value)

    @ExitBars.setter
    def ExitBars(self, value):
        self._pExitBars.Value = value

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


    def OnReseted(self):
        super(ai_volume_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ai_volume_strategy, self).OnStarted2(time)
        self._reset_state()
        self._price = ExponentialMovingAverage()
        self._price.Length = self.PriceEmaLength
        self._volume = ExponentialMovingAverage()
        self._volume.Length = self.VolumeEmaLength
        if self.ExitBars < 1 or self.VolumeMultiplier <= 0:
            raise InvalidOperationException("Positive volume and holding parameters are required.")
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._price)
            self._plot(self.CreateChartArea(), self._volume)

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
        price = self._candle_value(self._price, candle)
        volume = self._number_value(self._volume, float(candle.TotalVolume), candle.OpenTime)
        if not self._price.IsFormed or not self._volume.IsFormed:
            return
        spike = float(candle.TotalVolume) > volume * self.VolumeMultiplier
        is_buy = spike and float(candle.ClosePrice) > price and candle.ClosePrice > candle.OpenPrice
        is_sell = spike and float(candle.ClosePrice) < price and candle.ClosePrice < candle.OpenPrice
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        expired = self._entry_index >= 0 and self._bar_index - self._entry_index >= self.ExitBars
        target = None
        if self.Position > 0 and (False or expired):
            target = Decimal.Zero
        if self.Position < 0 and (False or expired):
            target = Decimal.Zero
        if can_enter and self.Position == 0:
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
        return ai_volume_strategy()
