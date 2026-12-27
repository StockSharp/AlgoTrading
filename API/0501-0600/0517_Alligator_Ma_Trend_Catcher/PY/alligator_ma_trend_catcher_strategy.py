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


class alligator_ma_trend_catcher_strategy(Strategy):
    def __init__(self):
        super(alligator_ma_trend_catcher_strategy, self).__init__()
        self._pJawLength = self.Param("JawLength", 13).SetDisplay("Jaw Length", "Jaw Length", "Strategy")
        self._pTeethLength = self.Param("TeethLength", 8).SetDisplay("Teeth Length", "Teeth Length", "Strategy")
        self._pLipsLength = self.Param("LipsLength", 5).SetDisplay("Lips Length", "Lips Length", "Strategy")
        self._pTrendlineLength = self.Param("TrendlineLength", 200).SetDisplay("Trendline Length", "Trendline Length", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 30).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pJawShift = self.Param("JawShift", 8).SetDisplay("Jaw Shift", "Jaw Shift", "Strategy")
        self._pTeethShift = self.Param("TeethShift", 5).SetDisplay("Teeth Shift", "Teeth Shift", "Strategy")
        self._pLipsShift = self.Param("LipsShift", 3).SetDisplay("Lips Shift", "Lips Shift", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def JawLength(self):
        return int(self._pJawLength.Value)

    @JawLength.setter
    def JawLength(self, value):
        self._pJawLength.Value = value

    @property
    def TeethLength(self):
        return int(self._pTeethLength.Value)

    @TeethLength.setter
    def TeethLength(self, value):
        self._pTeethLength.Value = value

    @property
    def LipsLength(self):
        return int(self._pLipsLength.Value)

    @LipsLength.setter
    def LipsLength(self, value):
        self._pLipsLength.Value = value

    @property
    def TrendlineLength(self):
        return int(self._pTrendlineLength.Value)

    @TrendlineLength.setter
    def TrendlineLength(self, value):
        self._pTrendlineLength.Value = value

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

    @property
    def JawShift(self):
        return int(self._pJawShift.Value)

    @JawShift.setter
    def JawShift(self, value):
        self._pJawShift.Value = value

    @property
    def TeethShift(self):
        return int(self._pTeethShift.Value)

    @TeethShift.setter
    def TeethShift(self, value):
        self._pTeethShift.Value = value

    @property
    def LipsShift(self):
        return int(self._pLipsShift.Value)

    @LipsShift.setter
    def LipsShift(self, value):
        self._pLipsShift.Value = value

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
        self._jaw_values = []
        self._teeth_values = []
        self._lips_values = []

    def OnReseted(self):
        super(alligator_ma_trend_catcher_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(alligator_ma_trend_catcher_strategy, self).OnStarted2(time)
        self._reset_state()
        self._jaw = SmoothedMovingAverage()
        self._jaw.Length = self.JawLength
        self._teeth = SmoothedMovingAverage()
        self._teeth.Length = self.TeethLength
        self._lips = SmoothedMovingAverage()
        self._lips.Length = self.LipsLength
        self._trend = ExponentialMovingAverage()
        self._trend.Length = self.TrendlineLength
        if min(self.JawShift, self.TeethShift, self.LipsShift) < 0:
            raise InvalidOperationException("Alligator shifts cannot be negative.")
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._jaw)
            self._plot(area, self._teeth)
            self._plot(area, self._lips)
            self._plot(area, self._trend)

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
        median = float(candle.HighPrice + candle.LowPrice) / 2.0
        jaw_value = self._number_value(self._jaw, median, candle.OpenTime)
        teeth_value = self._number_value(self._teeth, median, candle.OpenTime)
        lips_value = self._number_value(self._lips, median, candle.OpenTime)
        trend = self._candle_value(self._trend, candle)
        if self._jaw.IsFormed:
            self._jaw_values.append(jaw_value)
        if self._teeth.IsFormed:
            self._teeth_values.append(teeth_value)
        if self._lips.IsFormed:
            self._lips_values.append(lips_value)
        if len(self._jaw_values) > self.JawShift + 1:
            self._jaw_values.pop(0)
        if len(self._teeth_values) > self.TeethShift + 1:
            self._teeth_values.pop(0)
        if len(self._lips_values) > self.LipsShift + 1:
            self._lips_values.pop(0)
        if len(self._jaw_values) <= self.JawShift or len(self._teeth_values) <= self.TeethShift or len(self._lips_values) <= self.LipsShift or not self._trend.IsFormed:
            return
        jaw = self._jaw_values[-self.JawShift-1]
        teeth = self._teeth_values[-self.TeethShift-1]
        lips = self._lips_values[-self.LipsShift-1]
        up = lips > teeth and teeth > jaw
        down = lips < teeth and teeth < jaw
        is_buy = up and float(candle.ClosePrice) > trend
        is_sell = down and float(candle.ClosePrice) < trend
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
        if self.Position > 0 and (down or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (up or expired or is_buy):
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
        return alligator_ma_trend_catcher_strategy()
