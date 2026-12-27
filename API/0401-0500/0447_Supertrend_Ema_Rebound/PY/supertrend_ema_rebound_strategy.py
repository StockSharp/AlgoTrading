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


class supertrend_ema_rebound_strategy(Strategy):
    def __init__(self):
        super(supertrend_ema_rebound_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 10).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pAtrFactor = self.Param("AtrFactor", 3.0).SetDisplay("Atr Factor", "Atr Factor", "Strategy")
        self._pEmaLength = self.Param("EmaLength", 20).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pIsLongEnabled = self.Param("IsLongEnabled", True).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy")
        self._pIsShortEnabled = self.Param("IsShortEnabled", False).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy")
        self._pTakeProfitPercent = self.Param("TakeProfitPercent", 0.0).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def AtrFactor(self):
        return float(self._pAtrFactor.Value)

    @AtrFactor.setter
    def AtrFactor(self, value):
        self._pAtrFactor.Value = value

    @property
    def EmaLength(self):
        return int(self._pEmaLength.Value)

    @EmaLength.setter
    def EmaLength(self, value):
        self._pEmaLength.Value = value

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

    @property
    def TakeProfitPercent(self):
        return float(self._pTakeProfitPercent.Value)

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._pTakeProfitPercent.Value = value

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
        self._previous_trend,self._previous_ema = None,None
        self._previous_close = 0.0

    def OnReseted(self):
        super(supertrend_ema_rebound_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(supertrend_ema_rebound_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._trend = SuperTrend()
        self._trend.Length = self.AtrPeriod
        self._trend.Multiplier = self.AtrFactor
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(self.TakeProfitPercent), UnitTypes.Percent), Unit(Decimal(0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._trend)
            self._plot(area, self._ema)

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
        was_up,previous_ema,previous_close = self._previous_trend,self._previous_ema,self._previous_close
        self._previous_close = float(candle.ClosePrice)
        if self._ema.IsFormed:
            self._previous_ema = ema
        if self._trend.IsFormed and not trend.IsEmpty:
            self._previous_trend = trend.IsUpTrend
        if not self._ema.IsFormed or not self._trend.IsFormed or trend.IsEmpty or was_up is None or previous_ema is None:
            return
        up = trend.IsUpTrend
        turned_up,turned_down = up and not was_up,not up and was_up
        self._trade_signals(self.IsLongEnabled and (turned_up or up and previous_close < previous_ema and float(candle.ClosePrice) > ema),
            self.IsShortEnabled and (turned_down or not up and previous_close > previous_ema and float(candle.ClosePrice) < ema),turned_down,turned_up)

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
        return supertrend_ema_rebound_strategy()
