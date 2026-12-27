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


class adx_tester_strategy(Strategy):
    def __init__(self):
        super(adx_tester_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pAdxLength = self.Param("AdxLength", 14).SetDisplay("Adx Length", "Adx Length", "Strategy")
        self._pAdxKeyLevel = self.Param("AdxKeyLevel", 20).SetDisplay("Adx Key Level", "Adx Key Level", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pMomentumLength = self.Param("MomentumLength", 20).SetDisplay("Momentum Length", "Momentum Length", "Strategy")
        self._pIsMomentumExitEnabled = self.Param("IsMomentumExitEnabled", True).SetDisplay("Is Momentum Exit Enabled", "Is Momentum Exit Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def AdxLength(self):
        return int(self._pAdxLength.Value)

    @AdxLength.setter
    def AdxLength(self, value):
        self._pAdxLength.Value = value

    @property
    def AdxKeyLevel(self):
        return int(self._pAdxKeyLevel.Value)

    @AdxKeyLevel.setter
    def AdxKeyLevel(self, value):
        self._pAdxKeyLevel.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def MomentumLength(self):
        return int(self._pMomentumLength.Value)

    @MomentumLength.setter
    def MomentumLength(self, value):
        self._pMomentumLength.Value = value

    @property
    def IsMomentumExitEnabled(self):
        return self._pIsMomentumExitEnabled.Value

    @IsMomentumExitEnabled.setter
    def IsMomentumExitEnabled(self, value):
        self._pIsMomentumExitEnabled.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._adx = None
        self._slope = None
        self._cooldown = 0
        self._previous = []

    def OnReseted(self):
        super(adx_tester_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(adx_tester_strategy, self).OnStarted2(time)
        self._reset_state()
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxLength
        self._slope = LinearRegSlope()
        self._slope.Length = self.MomentumLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._adx)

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

        value = process_candle(self._adx,candle)
        slope = self._candle_value(self._slope,candle)
        if not self._adx.IsFormed or not self._slope.IsFormed or value.MovingAverage is None:
            return
        adx = float(value.MovingAverage)
        previous = list(self._previous)
        self._previous = (self._previous+[(adx,slope)])[-2:]
        if len(previous) < 2:
            return
        peak = previous[1][1] > previous[0][1] and previous[1][1] > slope
        adx_peak = previous[1][0] > previous[0][0] and previous[1][0] > adx
        enter = adx > self.AdxKeyLevel and (peak and adx < previous[1][0] or adx_peak and previous[1][1] < 0 and slope > previous[1][1])
        self._trade_signals(enter,False,self.IsMomentumExitEnabled and peak or adx < self.AdxKeyLevel,False)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        position = float(self.Position)
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            self._cooldown = self.CooldownBars
            return
        direction = 1 if buy else -1 if sell else 0
        if not cooling and direction != 0 and position == 0:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return


    def CreateClone(self):
        return adx_tester_strategy()
