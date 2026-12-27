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
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class keltner_rsi_divergence_strategy(Strategy):
    def __init__(self):
        super(keltner_rsi_divergence_strategy, self).__init__()
        self._pEmaPeriod = self.Param("EmaPeriod", 20).SetDisplay("Ema Period", "Ema Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 2.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 72).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pDivergenceLookback = self.Param("DivergenceLookback", 5).SetDisplay("Divergence Lookback", "Divergence Lookback", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def EmaPeriod(self):
        return int(self._pEmaPeriod.Value)

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._pEmaPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def RsiPeriod(self):
        return int(self._pRsiPeriod.Value)

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def DivergenceLookback(self):
        return int(self._pDivergenceLookback.Value)

    @DivergenceLookback.setter
    def DivergenceLookback(self, value):
        self._pDivergenceLookback.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._pivots = []

    def OnReseted(self):
        super(keltner_rsi_divergence_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(keltner_rsi_divergence_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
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
        mean = self._candle_value(self._ema,candle)
        atr = self._candle_value(self._atr,candle)
        rsi = self._candle_value(self._rsi,candle)
        divergence = self._divergence()
        ready = len(self._pivots) >= self.DivergenceLookback*2
        if self._rsi.IsFormed:
            self._pivots.append((float(candle.HighPrice),float(candle.LowPrice),rsi))
            self._pivots = self._pivots[-self.DivergenceLookback*2:]
        if not ready or not self._ema.IsFormed or not self._atr.IsFormed or not self._rsi.IsFormed:
            return
        price = float(candle.ClosePrice)
        self._trade_signals(price <= mean-self.AtrMultiplier*atr+atr*0.1 and divergence > 0,
            price >= mean+self.AtrMultiplier*atr-atr*0.1 and divergence < 0,
            price >= mean or rsi >= 50,price <= mean or rsi <= 50)

    def _trade_signals(self, long_signal, short_signal, close_long, close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if close_long if self.Position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling:
            return
        side = 1 if long_signal else -1 if short_signal else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def _divergence(self):
        n = self.DivergenceLookback
        if len(self._pivots) < n*2:
            return 0
        older,recent = self._pivots[:n],self._pivots[n:]
        old_low,new_low = min(older,key=lambda x:x[1]),min(recent,key=lambda x:x[1])
        old_high,new_high = max(older,key=lambda x:x[0]),max(recent,key=lambda x:x[0])
        if new_low[1] < old_low[1] and new_low[2] > old_low[2]:
            return 1
        return -1 if new_high[0] > old_high[0] and new_high[2] < old_high[2] else 0

    def CreateClone(self):
        return keltner_rsi_divergence_strategy()
