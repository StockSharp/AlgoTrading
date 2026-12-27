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


class macd_adaptive_histogram_strategy(Strategy):
    def __init__(self):
        super(macd_adaptive_histogram_strategy, self).__init__()
        self._pFastPeriod = self.Param("FastPeriod", 12).SetDisplay("Fast Period", "Fast Period", "Strategy")
        self._pSlowPeriod = self.Param("SlowPeriod", 26).SetDisplay("Slow Period", "Slow Period", "Strategy")
        self._pSignalPeriod = self.Param("SignalPeriod", 9).SetDisplay("Signal Period", "Signal Period", "Strategy")
        self._pHistogramAvgPeriod = self.Param("HistogramAvgPeriod", 20).SetDisplay("Histogram Avg Period", "Histogram Avg Period", "Strategy")
        self._pStdDevMultiplier = self.Param("StdDevMultiplier", 2.0).SetDisplay("Std Dev Multiplier", "Std Dev Multiplier", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 16).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def FastPeriod(self):
        return int(self._pFastPeriod.Value)

    @FastPeriod.setter
    def FastPeriod(self, value):
        self._pFastPeriod.Value = value

    @property
    def SlowPeriod(self):
        return int(self._pSlowPeriod.Value)

    @SlowPeriod.setter
    def SlowPeriod(self, value):
        self._pSlowPeriod.Value = value

    @property
    def SignalPeriod(self):
        return int(self._pSignalPeriod.Value)

    @SignalPeriod.setter
    def SignalPeriod(self, value):
        self._pSignalPeriod.Value = value

    @property
    def HistogramAvgPeriod(self):
        return int(self._pHistogramAvgPeriod.Value)

    @HistogramAvgPeriod.setter
    def HistogramAvgPeriod(self, value):
        self._pHistogramAvgPeriod.Value = value

    @property
    def StdDevMultiplier(self):
        return float(self._pStdDevMultiplier.Value)

    @StdDevMultiplier.setter
    def StdDevMultiplier(self, value):
        self._pStdDevMultiplier.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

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
        self._pending_order = None
        self._cooldown = 0

    def OnReseted(self):
        super(macd_adaptive_histogram_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(macd_adaptive_histogram_strategy, self).OnStarted2(time)
        self._reset_state()
        self._macd = MovingAverageConvergenceDivergenceSignal()
        self._macd.Macd.ShortMa.Length = self.FastPeriod
        self._macd.Macd.LongMa.Length = self.SlowPeriod
        self._macd.SignalMa.Length = self.SignalPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.HistogramAvgPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.HistogramAvgPeriod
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
            self._plot(self.CreateChartArea(), self._macd)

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
        result = process_candle(self._macd, candle)
        if not self._macd.IsFormed or result.Macd is None or result.Signal is None:
            return
        histogram = float(result.Macd)-float(result.Signal)
        mean = self._number_value(self._mean,histogram,candle.OpenTime)
        deviation = self._number_value(self._deviation,histogram,candle.OpenTime)
        if not self._mean.IsFormed or not self._deviation.IsFormed:
            return
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade or cooling:
            return
        if self.Position != 0:
            if (histogram <= mean) if self.Position > 0 else (histogram >= mean):
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        side = 1 if deviation > 0 and histogram > 0 and histogram >= mean+self.StdDevMultiplier*deviation else -1 if deviation > 0 and histogram < 0 and histogram <= mean-self.StdDevMultiplier*deviation else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return macd_adaptive_histogram_strategy()
