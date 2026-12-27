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


class improvisando_strategy(Strategy):
    def __init__(self):
        super(improvisando_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pEmaLength = self.Param("EmaLength", 10).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 15).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pIsLongEnabled = self.Param("IsLongEnabled", True).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy")
        self._pIsShortEnabled = self.Param("IsShortEnabled", True).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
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
    def IsLongEnabled(self):
        return self._pIsLongEnabled.Value

    @IsLongEnabled.setter
    def IsLongEnabled(self, value):
        self._pIsLongEnabled.Value = value

    @property
    def IsShortEnabled(self):
        return self._pIsShortEnabled.Value

    @IsShortEnabled.setter
    def IsShortEnabled(self, value):
        self._pIsShortEnabled.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._ema = None
        self._rsi = None
        self._cooldown = 0
        self._previous_rsi = None

    def OnReseted(self):
        super(improvisando_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(improvisando_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(self.CreateChartArea(), self._rsi)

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

        ema,rsi = self._candle_value(self._ema,candle),self._candle_value(self._rsi,candle)
        previous = self._previous_rsi
        if self._rsi.IsFormed:
            self._previous_rsi = rsi
        if not self._ema.IsFormed or not self._rsi.IsFormed or previous is None:
            return
        bullish = float(candle.ClosePrice) > ema and rsi > 50 and previous <= 50
        bearish = float(candle.ClosePrice) < ema and rsi < 50 and previous >= 50
        self._trade_signals(self.IsLongEnabled and bullish,self.IsShortEnabled and bearish,bearish,bullish)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        position = float(self.Position)
        direction = 1 if buy else -1 if sell else 0
        if not cooling and direction != 0 and (position > 0)-(position < 0) != direction:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            self._cooldown = self.CooldownBars


    def CreateClone(self):
        return improvisando_strategy()
