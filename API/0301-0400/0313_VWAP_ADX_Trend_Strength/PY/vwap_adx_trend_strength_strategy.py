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


class vwap_adx_trend_strength_strategy(Strategy):
    def __init__(self):
        super(vwap_adx_trend_strength_strategy, self).__init__()
        self._pAdxPeriod = self.Param("AdxPeriod", 14).SetDisplay("Adx Period", "Adx Period", "Strategy")
        self._pAdxThreshold = self.Param("AdxThreshold", 25.0).SetDisplay("Adx Threshold", "Adx Threshold", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 72).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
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

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._vwap_line = None
        self._pending_order = None
        self._cooldown = 0
        self._weighted_price = 0.0
        self._total_volume = 0.0

    def OnReseted(self):
        super(vwap_adx_trend_strength_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(vwap_adx_trend_strength_strategy, self).OnStarted2(time)
        self._reset_state()
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxPeriod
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
            self._vwap_line = area.Chart.CreateLineElement()
            self._vwap_line.FullTitle = "VWAP"
            area.Chart.AddElement(area, self._vwap_line)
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
        self._weighted_price += (float(candle.HighPrice)+float(candle.LowPrice)+float(candle.ClosePrice))/3*float(candle.TotalVolume)
        self._total_volume += float(candle.TotalVolume)
        result = process_candle(self._adx,candle)
        if not self._adx.IsFormed or self._total_volume <= 0 or result.MovingAverage is None or result.Dx.Plus is None or result.Dx.Minus is None:
            return
        adx,plus,minus = float(result.MovingAverage),float(result.Dx.Plus),float(result.Dx.Minus)
        vwap = self._weighted_price/self._total_volume
        if self._vwap_line is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(candle.OpenTime).Add(self._vwap_line, float(vwap), float("nan"))
            chart.Draw(data)
        price = float(candle.ClosePrice)
        self._trade_signals(adx >= self.AdxThreshold and plus > minus and price > vwap,
                            adx >= self.AdxThreshold and plus < minus and price < vwap,
                            price <= vwap or adx < self.AdxThreshold*.8 or plus < minus,
                            price >= vwap or adx < self.AdxThreshold*.8 or plus > minus)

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

    def CreateClone(self):
        return vwap_adx_trend_strength_strategy()
