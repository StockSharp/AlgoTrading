import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)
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


class vwap_adx_trend_strategy(Strategy):
    def __init__(self):
        super(vwap_adx_trend_strategy, self).__init__()
        self._pAdxPeriod = self.Param("AdxPeriod", 14).SetDisplay("Adx Period", "Adx Period", "Strategy")
        self._pAdxThreshold = self.Param("AdxThreshold", 25.0).SetDisplay("Adx Threshold", "Adx Threshold", "Strategy")
        self._pAdxExitThreshold = self.Param("AdxExitThreshold", 20.0).SetDisplay("Adx Exit Threshold", "Adx Exit Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalCooldownBars = self.Param("SignalCooldownBars", 4).SetDisplay("Signal Cooldown Bars", "Signal Cooldown Bars", "Strategy")
        self._pStochPeriod = self.Param("StochPeriod", 14).SetDisplay("Stoch Period", "Stoch Period", "Strategy")
        self._pKPeriod = self.Param("KPeriod", 3).SetDisplay("KPeriod", "KPeriod", "Strategy")
        self._pDPeriod = self.Param("DPeriod", 3).SetDisplay("DPeriod", "DPeriod", "Strategy")
        self._pDivergenceLookback = self.Param("DivergenceLookback", 5).SetDisplay("Divergence Lookback", "Divergence Lookback", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def AdxPeriod(self):
        return int(self._pAdxPeriod.Value)

    @AdxPeriod.setter
    def AdxPeriod(self, value):
        self._pAdxPeriod.Value = value

    @property
    def AdxThreshold(self):
        return float(self._pAdxThreshold.Value)

    @AdxThreshold.setter
    def AdxThreshold(self, value):
        self._pAdxThreshold.Value = value

    @property
    def AdxExitThreshold(self):
        return float(self._pAdxExitThreshold.Value)

    @AdxExitThreshold.setter
    def AdxExitThreshold(self, value):
        self._pAdxExitThreshold.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SignalCooldownBars(self):
        return int(self._pSignalCooldownBars.Value)

    @SignalCooldownBars.setter
    def SignalCooldownBars(self, value):
        self._pSignalCooldownBars.Value = value

    @property
    def StochPeriod(self):
        return int(self._pStochPeriod.Value)

    @StochPeriod.setter
    def StochPeriod(self, value):
        self._pStochPeriod.Value = value

    @property
    def KPeriod(self):
        return int(self._pKPeriod.Value)

    @KPeriod.setter
    def KPeriod(self, value):
        self._pKPeriod.Value = value

    @property
    def DPeriod(self):
        return int(self._pDPeriod.Value)

    @DPeriod.setter
    def DPeriod(self, value):
        self._pDPeriod.Value = value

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
        self._vwap_line = None
        self._pending_order = None
        self._cooldown = 0
        self._weighted = self._volume = 0.0
        self._pivots = []

    def OnReseted(self):
        super(vwap_adx_trend_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(vwap_adx_trend_strategy, self).OnStarted2(time)
        self._reset_state()
        self._raw_k = StochasticK()
        self._raw_k.Length = self.StochPeriod
        self._k = SimpleMovingAverage()
        self._k.Length = self.KPeriod
        self._d = SimpleMovingAverage()
        self._d.Length = self.DPeriod
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(2.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._vwap_line = area.Chart.CreateLineElement()
            self._vwap_line.FullTitle = "VWAP"
            area.Chart.AddElement(area, self._vwap_line)
            self._plot(self.CreateChartArea(), self._raw_k)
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
        self._weighted += (float(candle.HighPrice)+float(candle.LowPrice)+float(candle.ClosePrice))/3.0*float(candle.TotalVolume)
        self._volume += float(candle.TotalVolume)
        vwap = self._weighted/self._volume if self._volume > 0 else float(candle.ClosePrice)
        if self._vwap_line is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(candle.OpenTime).Add(self._vwap_line, float(vwap), float("nan"))
            chart.Draw(data)
        adx = process_candle(self._adx,candle)
        raw_k = self._candle_value(self._raw_k,candle)
        if not self._raw_k.IsFormed:
            return
        k = self._number_value(self._k,raw_k,candle.OpenTime)
        if not self._k.IsFormed:
            return
        self._number_value(self._d,k,candle.OpenTime)
        divergence = self._divergence()
        ready = len(self._pivots) >= self.DivergenceLookback*2
        self._pivots.append((float(candle.HighPrice),float(candle.LowPrice),k))
        self._pivots = self._pivots[-self.DivergenceLookback*2:]
        if not ready or not self._d.IsFormed or not self._adx.IsFormed or adx.MovingAverage is None:
            return
        strength = float(adx.MovingAverage)
        price = float(candle.ClosePrice)
        self._trade_signals(strength >= self.AdxThreshold and divergence > 0 and price < vwap,
            strength >= self.AdxThreshold and divergence < 0 and price > vwap,
            price >= vwap or strength < self.AdxExitThreshold or k >= 80,
            price <= vwap or strength < self.AdxExitThreshold or k <= 20)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if not cooling and side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars
            return
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.SignalCooldownBars
        elif not cooling and side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars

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
        return vwap_adx_trend_strategy()
