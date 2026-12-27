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


class averaging_down_strategy(Strategy):
    def __init__(self):
        super(averaging_down_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pEmaLength = self.Param("EmaLength", 50).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 2.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pTpPercent = self.Param("TpPercent", 2.0).SetDisplay("Tp Percent", "Tp Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pBaseDeviationPercent = self.Param("BaseDeviationPercent", 1.0).SetDisplay("Base Deviation Percent", "Base Deviation Percent", "Strategy")
        self._pStepScale = self.Param("StepScale", 1.5).SetDisplay("Step Scale", "Step Scale", "Strategy")
        self._pDcaSizeMultiplier = self.Param("DcaSizeMultiplier", 2.0).SetDisplay("Dca Size Multiplier", "Dca Size Multiplier", "Strategy")
        self._pMaxDcaLevels = self.Param("MaxDcaLevels", 3).SetDisplay("Max Dca Levels", "Max Dca Levels", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self.OwnTradeReceived += self._record_last_fill
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def EmaLength(self):
        return int(self._pEmaLength.Value)

    @EmaLength.setter
    def EmaLength(self, value):
        self._pEmaLength.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def TpPercent(self):
        return float(self._pTpPercent.Value)

    @TpPercent.setter
    def TpPercent(self, value):
        self._pTpPercent.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def BaseDeviationPercent(self):
        return float(self._pBaseDeviationPercent.Value)

    @BaseDeviationPercent.setter
    def BaseDeviationPercent(self, value):
        self._pBaseDeviationPercent.Value = value

    @property
    def StepScale(self):
        return float(self._pStepScale.Value)

    @StepScale.setter
    def StepScale(self, value):
        self._pStepScale.Value = value

    @property
    def DcaSizeMultiplier(self):
        return float(self._pDcaSizeMultiplier.Value)

    @DcaSizeMultiplier.setter
    def DcaSizeMultiplier(self, value):
        self._pDcaSizeMultiplier.Value = value

    @property
    def MaxDcaLevels(self):
        return int(self._pMaxDcaLevels.Value)

    @MaxDcaLevels.setter
    def MaxDcaLevels(self, value):
        self._pMaxDcaLevels.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._level = self._cooldown = 0
        self._last_fill = 0.0

    def OnReseted(self):
        super(averaging_down_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(averaging_down_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        if min(self.AtrMultiplier, self.TpPercent, self.BaseDeviationPercent, self.DcaSizeMultiplier) <= 0 or self.StepScale < 1 or self.MaxDcaLevels < 0 or self.CooldownBars < 0:
            raise InvalidOperationException("Invalid band, take-profit, averaging or cooldown parameters.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)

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
        ema = self._candle_value(self._ema, candle)
        atr = self._candle_value(self._atr, candle)
        if not self._ema.IsFormed or not self._atr.IsFormed:
            return
        if self._cooldown > 0:
            self._cooldown -= 1
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position != 0:
            take = price >= self._entry_price * (1.0 + self.TpPercent / 100.0) if self.Position > 0 else price <= self._entry_price * (1.0 - self.TpPercent / 100.0)
            if take:
                self._apply_target(Decimal.Zero)
                self._cooldown = self.CooldownBars
                return
            deviation = self.BaseDeviationPercent * self.StepScale ** self._level / 100.0
            adverse = price <= self._last_fill * (1.0 - deviation) if self.Position > 0 else price >= self._last_fill * (1.0 + deviation)
            if self._level >= self.MaxDcaLevels or not adverse:
                return
            step = self.Security.VolumeStep if self.Security.VolumeStep is not None else Decimal.One
            multiplier = Decimal(self.DcaSizeMultiplier)
            size = self.Volume
            for level in range(self._level + 1):
                size = Decimal.Multiply(size, multiplier)
            quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(size, step)), step)
            if self.Security.MaxVolume is not None:
                maximum = Decimal.Multiply(Decimal.Floor(Decimal.Divide(self.Security.MaxVolume, step)), step)
                if quantity > maximum:
                    quantity = maximum
            minimum = self.Security.MinVolume if self.Security.MinVolume is not None else step
            if quantity < minimum:
                return
            signed = quantity if self.Position > 0 else Decimal.Negate(quantity)
            self._apply_target(Decimal.Add(self.Position, signed))
            self._level += 1
            return
        if self._cooldown > 0:
            return
        direction = 1 if price > ema + atr * self.AtrMultiplier else -1 if price < ema - atr * self.AtrMultiplier else 0
        if direction:
            self._level = 0
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))

    def _record_last_fill(self, subscription, fill):
        self._last_fill = float(fill.Trade.TradePrice)

    def CreateClone(self):
        return averaging_down_strategy()
