import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class dca_dual_trailing_strategy(Strategy):
    """DCA Dual Trailing Strategy"""

    def __init__(self):
        super(dca_dual_trailing_strategy, self).__init__()
        self._settings = {}
        self._settings["FastEmaPeriod"] = self.Param("FastEmaPeriod", 12).SetDisplay("FastEmaPeriod", "Fast close EMA.", "Parameters")
        self._settings["SlowEmaPeriod"] = self.Param("SlowEmaPeriod", 26).SetDisplay("SlowEmaPeriod", "Slow close EMA.", "Parameters")
        self._settings["IsDateFilterEnabled"] = self.Param("IsDateFilterEnabled", False).SetDisplay("IsDateFilterEnabled", "Require the entry date to reach StartTime.", "Parameters")
        self._settings["StartTime"] = self.Param("StartTime", DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("StartTime", "UTC start for new entries.", "Parameters")
        self._settings["IsAtrSpacing"] = self.Param("IsAtrSpacing", True).SetDisplay("IsAtrSpacing", "Use frozen entry ATR for safety-order spacing.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "Wilder ATR length.", "Parameters")
        self._settings["AtrSo1Multiplier"] = self.Param("AtrSo1Multiplier", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("AtrSo1Multiplier", "First safety distance in entry ATR.", "Parameters")
        self._settings["AtrSo2Multiplier"] = self.Param("AtrSo2Multiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("AtrSo2Multiplier", "Second safety distance in entry ATR.", "Parameters")
        self._settings["So1Percent"] = self.Param("So1Percent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("So1Percent", "First fallback distance in percent.", "Parameters")
        self._settings["So2Percent"] = self.Param("So2Percent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("So2Percent", "Second fallback distance in percent.", "Parameters")
        self._settings["CooldownBars"] = self.Param("CooldownBars", 1).SetDisplay("CooldownBars", "Completed-bar spacing between additions.", "Parameters")
        self._settings["BaseOrderUsd"] = self.Param("BaseOrderUsd", Decimal.Parse("1000", CultureInfo.InvariantCulture)).SetDisplay("BaseOrderUsd", "Base order notional in quote currency.", "Parameters")
        self._settings["SafetyOrder1Usd"] = self.Param("SafetyOrder1Usd", Decimal.Parse("1000", CultureInfo.InvariantCulture)).SetDisplay("SafetyOrder1Usd", "First safety order notional.", "Parameters")
        self._settings["SafetyOrder2Usd"] = self.Param("SafetyOrder2Usd", Decimal.Parse("2000", CultureInfo.InvariantCulture)).SetDisplay("SafetyOrder2Usd", "Second safety order notional.", "Parameters")
        self._settings["TrailingStopPercent"] = self.Param("TrailingStopPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TrailingStopPercent", "Standard trail from the best close.", "Parameters")
        self._settings["LockInTriggerPercent"] = self.Param("LockInTriggerPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("LockInTriggerPercent", "Gain from actual average entry activating the second trail.", "Parameters")
        self._settings["LockInTrailPercent"] = self.Param("LockInTrailPercent", Decimal.Parse("0.5", CultureInfo.InvariantCulture)).SetDisplay("LockInTrailPercent", "Second trail from best close after activation.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._fast = self._slow = self._atr = None
        self._previous_fast = self._previous_slow = None
        self._entry_price = self._filled_position = self._anchor = self._entry_atr = self._planned_atr = self._high = self._stop = Decimal(0)
        self._bar_index = self._last_add = self._stage = self._planned_stage = 0
        self._is_locked = False
        self.OwnTradeReceived += self._on_fill

    @property
    def FastEmaPeriod(self):
        return self._settings["FastEmaPeriod"].Value

    @FastEmaPeriod.setter
    def FastEmaPeriod(self, value):
        self._settings["FastEmaPeriod"].Value = value

    @property
    def SlowEmaPeriod(self):
        return self._settings["SlowEmaPeriod"].Value

    @SlowEmaPeriod.setter
    def SlowEmaPeriod(self, value):
        self._settings["SlowEmaPeriod"].Value = value

    @property
    def IsDateFilterEnabled(self):
        return self._settings["IsDateFilterEnabled"].Value

    @IsDateFilterEnabled.setter
    def IsDateFilterEnabled(self, value):
        self._settings["IsDateFilterEnabled"].Value = value

    @property
    def StartTime(self):
        return self._settings["StartTime"].Value

    @StartTime.setter
    def StartTime(self, value):
        self._settings["StartTime"].Value = value

    @property
    def IsAtrSpacing(self):
        return self._settings["IsAtrSpacing"].Value

    @IsAtrSpacing.setter
    def IsAtrSpacing(self, value):
        self._settings["IsAtrSpacing"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AtrSo1Multiplier(self):
        return self._settings["AtrSo1Multiplier"].Value

    @AtrSo1Multiplier.setter
    def AtrSo1Multiplier(self, value):
        self._settings["AtrSo1Multiplier"].Value = value

    @property
    def AtrSo2Multiplier(self):
        return self._settings["AtrSo2Multiplier"].Value

    @AtrSo2Multiplier.setter
    def AtrSo2Multiplier(self, value):
        self._settings["AtrSo2Multiplier"].Value = value

    @property
    def So1Percent(self):
        return self._settings["So1Percent"].Value

    @So1Percent.setter
    def So1Percent(self, value):
        self._settings["So1Percent"].Value = value

    @property
    def So2Percent(self):
        return self._settings["So2Percent"].Value

    @So2Percent.setter
    def So2Percent(self, value):
        self._settings["So2Percent"].Value = value

    @property
    def CooldownBars(self):
        return self._settings["CooldownBars"].Value

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._settings["CooldownBars"].Value = value

    @property
    def BaseOrderUsd(self):
        return self._settings["BaseOrderUsd"].Value

    @BaseOrderUsd.setter
    def BaseOrderUsd(self, value):
        self._settings["BaseOrderUsd"].Value = value

    @property
    def SafetyOrder1Usd(self):
        return self._settings["SafetyOrder1Usd"].Value

    @SafetyOrder1Usd.setter
    def SafetyOrder1Usd(self, value):
        self._settings["SafetyOrder1Usd"].Value = value

    @property
    def SafetyOrder2Usd(self):
        return self._settings["SafetyOrder2Usd"].Value

    @SafetyOrder2Usd.setter
    def SafetyOrder2Usd(self, value):
        self._settings["SafetyOrder2Usd"].Value = value

    @property
    def TrailingStopPercent(self):
        return self._settings["TrailingStopPercent"].Value

    @TrailingStopPercent.setter
    def TrailingStopPercent(self, value):
        self._settings["TrailingStopPercent"].Value = value

    @property
    def LockInTriggerPercent(self):
        return self._settings["LockInTriggerPercent"].Value

    @LockInTriggerPercent.setter
    def LockInTriggerPercent(self, value):
        self._settings["LockInTriggerPercent"].Value = value

    @property
    def LockInTrailPercent(self):
        return self._settings["LockInTrailPercent"].Value

    @LockInTrailPercent.setter
    def LockInTrailPercent(self, value):
        self._settings["LockInTrailPercent"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(dca_dual_trailing_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._fast = self._slow = self._atr = None
        self._previous_fast = self._previous_slow = None
        self._entry_price = self._filled_position = self._anchor = self._entry_atr = self._planned_atr = self._high = self._stop = Decimal(0)
        self._bar_index = self._last_add = self._stage = self._planned_stage = 0
        self._is_locked = False

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.FastEmaPeriod < 1 or self.SlowEmaPeriod <= self.FastEmaPeriod or self.StartTime.Kind != DateTimeKind.Utc or self.AtrLength < 1 or self.AtrSo1Multiplier <= 0 or self.AtrSo2Multiplier <= self.AtrSo1Multiplier or self.So1Percent <= 0 or self.So2Percent <= self.So1Percent or self.CooldownBars < 0 or self.BaseOrderUsd <= 0 or self.SafetyOrder1Usd <= 0 or self.SafetyOrder2Usd <= 0 or self.TrailingStopPercent <= 0 or self.TrailingStopPercent >= 100 or self.LockInTriggerPercent < 0 or self.LockInTrailPercent <= 0 or self.LockInTrailPercent >= 100 or self.Security.VolumeStep is None or self.Security.VolumeStep <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._fast = ExponentialMovingAverage(); self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage(); self._slow.Length = self.SlowEmaPeriod
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        super(dca_dual_trailing_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        fast = self._read(self._fast, candle.ClosePrice, candle.OpenTime); slow = self._read(self._slow, candle.ClosePrice, candle.OpenTime)
        pf, pl = self._previous_fast, self._previous_slow; self._previous_fast, self._previous_slow = fast, slow
        value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        if not self._can_trade() or not self._atr.IsFormed or fast is None or slow is None or pf is None or pl is None: return
        if self.Position > 0:
            if candle.ClosePrice <= self._stop or (pf >= pl and fast < slow): self._move_to(Decimal(0)); return
            self._high = max(self._high, candle.ClosePrice)
            if candle.ClosePrice >= self._entry_price * (Decimal(1) + self.LockInTriggerPercent / Decimal(100)): self._is_locked = True
            self._stop = max(self._stop, self._high * (Decimal(1) - self.TrailingStopPercent / Decimal(100)))
            if self._is_locked: self._stop = max(self._stop, self._high * (Decimal(1) - self.LockInTrailPercent / Decimal(100)))
            if self._stage >= 2 or self._bar_index - self._last_add < self.CooldownBars: return
            distance = self._entry_atr * (self.AtrSo1Multiplier if self._stage == 0 else self.AtrSo2Multiplier) if self.IsAtrSpacing else self._anchor * (self.So1Percent if self._stage == 0 else self.So2Percent) / Decimal(100)
            if candle.ClosePrice <= self._anchor - distance:
                quantity = self._quantity(self.SafetyOrder1Usd if self._stage == 0 else self.SafetyOrder2Usd, candle.ClosePrice)
                if quantity > 0: self._planned_stage = self._stage + 1; self._move_to(self.Position + quantity)
            return
        if self.Position == 0 and (not self.IsDateFilterEnabled or candle.OpenTime >= self.StartTime) and pf <= pl and fast > slow:
            quantity = self._quantity(self.BaseOrderUsd, candle.ClosePrice)
            if quantity > 0: self._planned_atr = value.GetValue[Decimal](None); self._planned_stage = 0; self._move_to(quantity)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _quantity(self, budget, price):
        if price <= 0: raise InvalidOperationException("A positive signal close is required for quote-currency sizing.")
        step = self.Security.VolumeStep; quantity = Math.Floor(budget / price / step) * step
        if self.Security.MaxVolume is not None: quantity = min(quantity, Math.Floor(self.Security.MaxVolume / step) * step)
        minimum = self.Security.MinVolume if self.Security.MinVolume is not None else step
        return quantity if quantity >= minimum else Decimal(0)

    def _on_fill(self, subscription, trade):
        current = self.Position; price = trade.Trade.TradePrice
        if self._filled_position == 0 and current > 0:
            self._entry_price = self._anchor = self._high = price; self._entry_atr = self._planned_atr
            self._stop = price * (Decimal(1) - self.TrailingStopPercent / Decimal(100))
            self._stage = 0; self._is_locked = False; self._last_add = self._bar_index
        elif current > self._filled_position:
            self._entry_price = (self._entry_price * self._filled_position + price * trade.Trade.TradeVolume) / current
            if self._planned_stage == 0:
                self._anchor = self._entry_price; self._high = max(self._high, self._entry_price)
                self._stop = max(self._stop, self._entry_price * (Decimal(1) - self.TrailingStopPercent / Decimal(100)))
            if self._planned_stage > self._stage: self._stage = self._planned_stage; self._last_add = self._bar_index
        self._filled_position = current

    def CreateClone(self):
        return dca_dual_trailing_strategy()
