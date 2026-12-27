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


class smc_bb_breakout_strategy(Strategy):
    def __init__(self):
        super(smc_bb_breakout_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBbLength = self.Param("BbLength", 34).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pBbWidth = self.Param("BbWidth", 2.0).SetDisplay("Bb Width", "Bb Width", "Strategy")
        self._pMomentumBodyPercent = self.Param("MomentumBodyPercent", 0.5).SetDisplay("Momentum Body Percent", "Momentum Body Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pSwingLength = self.Param("SwingLength", 2).SetDisplay("Swing Length", "Swing Length", "Strategy")
        self._pIsMomentumFilterEnabled = self.Param("IsMomentumFilterEnabled", True).SetDisplay("Is Momentum Filter Enabled", "Is Momentum Filter Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BbLength(self):
        return int(self._pBbLength.Value)

    @BbLength.setter
    def BbLength(self, value):
        self._pBbLength.Value = value

    @property
    def BbWidth(self):
        return float(self._pBbWidth.Value)

    @BbWidth.setter
    def BbWidth(self, value):
        self._pBbWidth.Value = value

    @property
    def MomentumBodyPercent(self):
        return float(self._pMomentumBodyPercent.Value)

    @MomentumBodyPercent.setter
    def MomentumBodyPercent(self, value):
        self._pMomentumBodyPercent.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def SwingLength(self):
        return int(self._pSwingLength.Value)

    @SwingLength.setter
    def SwingLength(self, value):
        self._pSwingLength.Value = value

    @property
    def IsMomentumFilterEnabled(self):
        return self._pIsMomentumFilterEnabled.Value

    @IsMomentumFilterEnabled.setter
    def IsMomentumFilterEnabled(self, value):
        self._pIsMomentumFilterEnabled.Value = value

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
        self._swing_high = self._swing_low = None
        self._last_bear_low = self._last_bull_high = None
        self._bull_block = self._bear_block = None
        self._previous_close = self._previous_upper = self._previous_lower = None
        self._structure = None

    def OnReseted(self):
        super(smc_bb_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(smc_bb_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength
        if self.SwingLength < 1 or not 0.0 <= self.MomentumBodyPercent <= 1.0:
            raise InvalidOperationException("A positive swing radius and a body fraction between zero and one are required.")
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)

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
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        self._pivots.append((float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._pivots) > self.SwingLength * 2 + 1:
            self._pivots.pop(0)
        if len(self._pivots) == self.SwingLength * 2 + 1:
            pivot = self._pivots[self.SwingLength]
            around = [bar for j, bar in enumerate(self._pivots) if j != self.SwingLength]
            if all(pivot[0] > bar[0] for bar in around):
                self._swing_high = pivot[0]
            if all(pivot[1] < bar[1] for bar in around):
                self._swing_low = pivot[1]
        previous_close = self._previous_close
        close = float(candle.ClosePrice)
        if previous_close is not None and self._swing_high is not None and previous_close <= self._swing_high < close:
            self._structure = Sides.Buy
            self._bull_block = self._last_bear_low
        elif previous_close is not None and self._swing_low is not None and previous_close >= self._swing_low > close:
            self._structure = Sides.Sell
            self._bear_block = self._last_bull_high
        if candle.ClosePrice < candle.OpenPrice:
            self._last_bear_low = float(candle.LowPrice)
        elif candle.ClosePrice > candle.OpenPrice:
            self._last_bull_high = float(candle.HighPrice)
        previous_upper, previous_lower = self._previous_upper, self._previous_lower
        self._previous_close = close
        self._previous_upper = mean + deviation * self.BbWidth if self._mean.IsFormed else None
        self._previous_lower = mean - deviation * self.BbWidth if self._mean.IsFormed else None
        if not self._mean.IsFormed or not self._deviation.IsFormed:
            return
        if previous_upper is None:
            return
        span = float(candle.HighPrice - candle.LowPrice)
        momentum = not self.IsMomentumFilterEnabled or span > 0 and abs(float(candle.ClosePrice - candle.OpenPrice)) / span >= self.MomentumBodyPercent
        is_buy = momentum and self._structure == Sides.Buy and previous_close <= previous_upper and close > self._previous_upper
        is_sell = momentum and self._structure == Sides.Sell and previous_close >= previous_lower and close < self._previous_lower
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
        if self.Position > 0 and (price < mean or self._bull_block is not None and price < self._bull_block or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (price > mean or self._bear_block is not None and price > self._bear_block or expired or is_buy):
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
        return smc_bb_breakout_strategy()
