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


class two_mars_okx_strategy(Strategy):
    def __init__(self):
        super(two_mars_okx_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBasisLength = self.Param("BasisLength", 30).SetDisplay("Basis Length", "Basis Length", "Strategy")
        self._pSignalLength = self.Param("SignalLength", 20).SetDisplay("Signal Length", "Signal Length", "Strategy")
        self._pSupertrendPeriod = self.Param("SupertrendPeriod", 20).SetDisplay("Supertrend Period", "Supertrend Period", "Strategy")
        self._pSupertrendMultiplier = self.Param("SupertrendMultiplier", 4.0).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy")
        self._pBbLength = self.Param("BbLength", 30).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pBbWidth = self.Param("BbWidth", 3.0).SetDisplay("Bb Width", "Bb Width", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 14).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pStopAtrMultiplier = self.Param("StopAtrMultiplier", 1.5).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy")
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
    def BasisLength(self):
        return int(self._pBasisLength.Value)

    @BasisLength.setter
    def BasisLength(self, value):
        self._pBasisLength.Value = value

    @property
    def SignalLength(self):
        return int(self._pSignalLength.Value)

    @SignalLength.setter
    def SignalLength(self, value):
        self._pSignalLength.Value = value

    @property
    def SupertrendPeriod(self):
        return int(self._pSupertrendPeriod.Value)

    @SupertrendPeriod.setter
    def SupertrendPeriod(self, value):
        self._pSupertrendPeriod.Value = value

    @property
    def SupertrendMultiplier(self):
        return float(self._pSupertrendMultiplier.Value)

    @SupertrendMultiplier.setter
    def SupertrendMultiplier(self, value):
        self._pSupertrendMultiplier.Value = value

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
    def StopAtrMultiplier(self):
        return float(self._pStopAtrMultiplier.Value)

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._pStopAtrMultiplier.Value = value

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

    def OnReseted(self):
        super(two_mars_okx_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(two_mars_okx_strategy, self).OnStarted2(time)
        self._reset_state()
        self._basis = ExponentialMovingAverage()
        self._basis.Length = self.BasisLength
        self._signal = ExponentialMovingAverage()
        self._signal.Length = self.SignalLength
        self._trend = SuperTrend()
        self._trend.Length = self.SupertrendPeriod
        self._trend.Multiplier = Decimal(self.SupertrendMultiplier)
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength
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
            self._plot(area, self._basis)
            self._plot(area, self._signal)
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
        basis = self._candle_value(self._basis, candle)
        signal = self._candle_value(self._signal, candle)
        trend = self._candle_value(self._trend, candle)
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        atr = self._candle_value(self._atr, candle)

        if not self._basis.IsFormed or not self._signal.IsFormed or not self._trend.IsFormed or not self._mean.IsFormed or not self._deviation.IsFormed or not self._atr.IsFormed:
            return
        previous = self._previous_difference
        self._previous_difference = signal - basis
        if previous is None:
            return
        is_buy = previous <= 0 and signal > basis and float(candle.ClosePrice) > trend
        is_sell = previous >= 0 and signal < basis and float(candle.ClosePrice) < trend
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
        if self.Position > 0 and (float(candle.HighPrice) >= mean + deviation * self.BbWidth or price <= self._entry_price - self._entry_atr * self.StopAtrMultiplier or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (float(candle.LowPrice) <= mean - deviation * self.BbWidth or price >= self._entry_price + self._entry_atr * self.StopAtrMultiplier or expired or is_buy):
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
        return two_mars_okx_strategy()
