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


class ma_bb_supertrend_strategy(Strategy):
    def __init__(self):
        super(ma_bb_supertrend_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pFastMaLength = self.Param("FastMaLength", 89).SetDisplay("Fast Ma Length", "Fast Ma Length", "Strategy")
        self._pBbLength = self.Param("BbLength", 30).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pSupertrendPeriod = self.Param("SupertrendPeriod", 20).SetDisplay("Supertrend Period", "Supertrend Period", "Strategy")
        self._pSupertrendFactor = self.Param("SupertrendFactor", 4.0).SetDisplay("Supertrend Factor", "Supertrend Factor", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pMaRatio = self.Param("MaRatio", 1.08).SetDisplay("Ma Ratio", "Ma Ratio", "Strategy")
        self._pBbWidth = self.Param("BbWidth", 3.0).SetDisplay("Bb Width", "Bb Width", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def FastMaLength(self):
        return int(self._pFastMaLength.Value)

    @FastMaLength.setter
    def FastMaLength(self, value):
        self._pFastMaLength.Value = value

    @property
    def BbLength(self):
        return int(self._pBbLength.Value)

    @BbLength.setter
    def BbLength(self, value):
        self._pBbLength.Value = value

    @property
    def SupertrendPeriod(self):
        return int(self._pSupertrendPeriod.Value)

    @SupertrendPeriod.setter
    def SupertrendPeriod(self, value):
        self._pSupertrendPeriod.Value = value

    @property
    def SupertrendFactor(self):
        return float(self._pSupertrendFactor.Value)

    @SupertrendFactor.setter
    def SupertrendFactor(self, value):
        self._pSupertrendFactor.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def MaRatio(self):
        return float(self._pMaRatio.Value)

    @MaRatio.setter
    def MaRatio(self, value):
        self._pMaRatio.Value = value

    @property
    def BbWidth(self):
        return float(self._pBbWidth.Value)

    @BbWidth.setter
    def BbWidth(self, value):
        self._pBbWidth.Value = value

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
        self._previous_difference = None

    def OnReseted(self):
        super(ma_bb_supertrend_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ma_bb_supertrend_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.MaRatio <= 1.0:
            raise InvalidOperationException("The slow-to-fast MA ratio must exceed one.")
        self._fast = SimpleMovingAverage()
        self._fast.Length = self.FastMaLength
        self._slow = SimpleMovingAverage()
        self._slow.Length = int(Math.Round(Decimal(self.FastMaLength * self.MaRatio), 0, __import__('System').MidpointRounding.AwayFromZero))
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength
        self._trend = SuperTrend()
        self._trend.Length = self.SupertrendPeriod
        self._trend.Multiplier = Decimal(self.SupertrendFactor)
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
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        mean = self._candle_value(self._mean, candle)
        width = self._candle_value(self._deviation, candle) * self.BbWidth
        trend = process_candle(self._trend, candle)
        previous = self._previous_difference
        self._previous_difference = fast - slow if self._slow.IsFormed else None
        if previous is None or not self._mean.IsFormed or not self._trend.IsFormed:
            return
        line = float(to_decimal(trend))
        is_buy = previous <= 0 and fast > slow and float(candle.ClosePrice) > line
        is_sell = previous >= 0 and fast < slow and float(candle.ClosePrice) < line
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
        if self.Position > 0 and (float(candle.HighPrice) >= mean + width or not trend.IsUpTrend or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (float(candle.LowPrice) <= mean - width or trend.IsUpTrend or expired or is_buy):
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
        return ma_bb_supertrend_strategy()
