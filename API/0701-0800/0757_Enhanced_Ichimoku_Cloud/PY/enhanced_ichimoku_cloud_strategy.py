import clr

clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, ValueTuple, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Level1Fields
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Algo.Indicators import ExponentialMovingAverage
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class enhanced_ichimoku_cloud_strategy(Strategy):
    def __init__(self):
        super(enhanced_ichimoku_cloud_strategy, self).__init__()
        self._pConversionPeriods = self.Param("ConversionPeriods", 7).SetDisplay("Conversion Periods", "Conversion Periods", "Strategy")
        self._pBasePeriods = self.Param("BasePeriods", 211).SetDisplay("Base Periods", "Base Periods", "Strategy")
        self._pLaggingSpan2Periods = self.Param("LaggingSpan2Periods", 120).SetDisplay("Lagging Span2Periods", "Lagging Span2Periods", "Strategy")
        self._pDisplacement = self.Param("Displacement", 41).SetDisplay("Displacement", "Displacement", "Strategy")
        self._pEmaPeriod = self.Param("EmaPeriod", 171).SetDisplay("Ema Period", "Ema Period", "Strategy")
        self._pBreakoutLookback = self.Param("BreakoutLookback", 25).SetDisplay("Breakout Lookback", "Breakout Lookback", "Strategy")
        self._pStartDate = self.Param("StartDate", DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("Start Date", "Start Date", "Strategy")
        self._pEndDate = self.Param("EndDate", DateTime(2069, 12, 31, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("End Date", "End Date", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def ConversionPeriods(self):
        return self._pConversionPeriods.Value

    @ConversionPeriods.setter
    def ConversionPeriods(self, value):
        self._pConversionPeriods.Value = value

    @property
    def BasePeriods(self):
        return self._pBasePeriods.Value

    @BasePeriods.setter
    def BasePeriods(self, value):
        self._pBasePeriods.Value = value

    @property
    def LaggingSpan2Periods(self):
        return self._pLaggingSpan2Periods.Value

    @LaggingSpan2Periods.setter
    def LaggingSpan2Periods(self, value):
        self._pLaggingSpan2Periods.Value = value

    @property
    def Displacement(self):
        return self._pDisplacement.Value

    @Displacement.setter
    def Displacement(self, value):
        self._pDisplacement.Value = value

    @property
    def EmaPeriod(self):
        return self._pEmaPeriod.Value

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._pEmaPeriod.Value = value

    @property
    def BreakoutLookback(self):
        return self._pBreakoutLookback.Value

    @BreakoutLookback.setter
    def BreakoutLookback(self, value):
        self._pBreakoutLookback.Value = value

    @property
    def StartDate(self):
        return self._pStartDate.Value

    @StartDate.setter
    def StartDate(self, value):
        self._pStartDate.Value = value

    @property
    def EndDate(self):
        return self._pEndDate.Value

    @EndDate.setter
    def EndDate(self, value):
        self._pEndDate.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._bars = []
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._capacity = 0

    def OnReseted(self):
        super(enhanced_ichimoku_cloud_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        if self.StartDate.Kind != DateTimeKind.Utc or self.EndDate.Kind != DateTimeKind.Utc or self.StartDate >= self.EndDate:
            raise InvalidOperationException("A positive UTC date window is required.")
        super(enhanced_ichimoku_cloud_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.ConversionPeriods, self.BasePeriods, self.LaggingSpan2Periods, self.Displacement, self.EmaPeriod, self.BreakoutLookback)*3+8)
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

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
        self._bars.append(candle)
        if len(self._bars) > self._capacity:
            self._bars.pop(0)
        ema = self._candle_value(self._ema, candle)
        last = len(self._bars) - 1
        warmup = max(self.ConversionPeriods, self.BasePeriods, self.LaggingSpan2Periods) + self.Displacement
        if len(self._bars) < warmup or not self._ema.IsFormed or last < self.BreakoutLookback or not self._can_trade:
            return
        def midpoint(end, length):
            sample = self._bars[end-length+1:end+1]
            return (max(float(b.HighPrice) for b in sample) + min(float(b.LowPrice) for b in sample)) / 2
        tenkan, kijun = midpoint(last, self.ConversionPeriods), midpoint(last, self.BasePeriods)
        shifted = last - self.Displacement
        span_a = (midpoint(shifted, self.ConversionPeriods) + midpoint(shifted, self.BasePeriods)) / 2
        span_b = midpoint(shifted, self.LaggingSpan2Periods)
        active = self.StartDate <= candle.OpenTime <= self.EndDate
        if self.Position > 0 and (not active or tenkan < kijun):
            self._apply_target(0)
        elif self.Position == 0 and active and span_a > span_b and candle.ClosePrice > self._bars[last-self.BreakoutLookback].HighPrice and tenkan > kijun and float(candle.ClosePrice) > ema:
            self._apply_target(self.Volume)

    def CreateClone(self):
        return enhanced_ichimoku_cloud_strategy()
