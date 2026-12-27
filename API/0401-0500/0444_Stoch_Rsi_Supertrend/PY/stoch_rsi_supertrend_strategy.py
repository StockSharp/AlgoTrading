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


class stoch_rsi_supertrend_strategy(Strategy):
    def __init__(self):
        super(stoch_rsi_supertrend_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pEmaLength = self.Param("EmaLength", 50).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pSupertrendLength = self.Param("SupertrendLength", 11).SetDisplay("Supertrend Length", "Supertrend Length", "Strategy")
        self._pSupertrendMultiplier = self.Param("SupertrendMultiplier", 2.0).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStochLength = self.Param("StochLength", 14).SetDisplay("Stoch Length", "Stoch Length", "Strategy")
        self._pKLength = self.Param("KLength", 3).SetDisplay("KLength", "KLength", "Strategy")
        self._pDLength = self.Param("DLength", 3).SetDisplay("DLength", "DLength", "Strategy")
        self._pIsLongEnabled = self.Param("IsLongEnabled", True).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy")
        self._pIsShortEnabled = self.Param("IsShortEnabled", False).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def EmaLength(self):
        return int(self._pEmaLength.Value)

    @EmaLength.setter
    def EmaLength(self, value):
        self._pEmaLength.Value = value

    @property
    def SupertrendLength(self):
        return int(self._pSupertrendLength.Value)

    @SupertrendLength.setter
    def SupertrendLength(self, value):
        self._pSupertrendLength.Value = value

    @property
    def SupertrendMultiplier(self):
        return float(self._pSupertrendMultiplier.Value)

    @SupertrendMultiplier.setter
    def SupertrendMultiplier(self, value):
        self._pSupertrendMultiplier.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def StochLength(self):
        return int(self._pStochLength.Value)

    @StochLength.setter
    def StochLength(self, value):
        self._pStochLength.Value = value

    @property
    def KLength(self):
        return int(self._pKLength.Value)

    @KLength.setter
    def KLength(self, value):
        self._pKLength.Value = value

    @property
    def DLength(self):
        return int(self._pDLength.Value)

    @DLength.setter
    def DLength(self, value):
        self._pDLength.Value = value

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
        self._trend = None
        self._cooldown = 0
        self._rsi = None
        self._rsis,self._raw_k,self._smooth_k = [],[],[]
        self._previous_k,self._previous_d = None,None

    def OnReseted(self):
        super(stoch_rsi_supertrend_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(stoch_rsi_supertrend_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._trend = SuperTrend()
        self._trend.Length = self.SupertrendLength
        self._trend.Multiplier = self.SupertrendMultiplier
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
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

        ema = self._candle_value(self._ema,candle)
        trend = process_candle(self._trend,candle)
        rsi = self._candle_value(self._rsi,candle)
        if not self._rsi.IsFormed:
            return
        self._rsis = (self._rsis+[rsi])[-self.StochLength:]
        if len(self._rsis) < self.StochLength:
            return
        low,high = min(self._rsis),max(self._rsis)
        self._raw_k = (self._raw_k+[50.0 if high == low else 100.0*(rsi-low)/(high-low)])[-self.KLength:]
        if len(self._raw_k) < self.KLength:
            return
        k = sum(self._raw_k)/self.KLength
        self._smooth_k = (self._smooth_k+[k])[-self.DLength:]
        if len(self._smooth_k) < self.DLength:
            return
        d = sum(self._smooth_k)/self.DLength
        pk,pd = self._previous_k,self._previous_d
        self._previous_k,self._previous_d = k,d
        if not self._ema.IsFormed or not self._trend.IsFormed or trend.IsEmpty or pk is None or pd is None:
            return
        up,down = k > d and pk <= pd,k < d and pk >= pd
        self._trade_signals(self.IsLongEnabled and float(candle.ClosePrice) > ema and trend.IsUpTrend and k < 20 and up,
            self.IsShortEnabled and float(candle.ClosePrice) < ema and not trend.IsUpTrend and k > 80 and down,k > 80 and down,k < 20 and up)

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
        return stoch_rsi_supertrend_strategy()
