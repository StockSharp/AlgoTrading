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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, AverageTrueRange, SimpleMovingAverage
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class eth_usdt_ema_crossover_strategy(Strategy):
    def __init__(self):
        super(eth_usdt_ema_crossover_strategy, self).__init__()
        self._pFastEmaPeriod = self.Param("FastEmaPeriod", 20).SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy")
        self._pSlowEmaPeriod = self.Param("SlowEmaPeriod", 50).SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy")
        self._pTrendEmaPeriod = self.Param("TrendEmaPeriod", 200).SetDisplay("Trend Ema Period", "Trend Ema Period", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pAtrAveragePeriod = self.Param("AtrAveragePeriod", 10).SetDisplay("Atr Average Period", "Atr Average Period", "Strategy")
        self._pVolumePeriod = self.Param("VolumePeriod", 20).SetDisplay("Volume Period", "Volume Period", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def FastEmaPeriod(self):
        return self._pFastEmaPeriod.Value

    @FastEmaPeriod.setter
    def FastEmaPeriod(self, value):
        self._pFastEmaPeriod.Value = value

    @property
    def SlowEmaPeriod(self):
        return self._pSlowEmaPeriod.Value

    @SlowEmaPeriod.setter
    def SlowEmaPeriod(self, value):
        self._pSlowEmaPeriod.Value = value

    @property
    def TrendEmaPeriod(self):
        return self._pTrendEmaPeriod.Value

    @TrendEmaPeriod.setter
    def TrendEmaPeriod(self, value):
        self._pTrendEmaPeriod.Value = value

    @property
    def RsiPeriod(self):
        return self._pRsiPeriod.Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def AtrPeriod(self):
        return self._pAtrPeriod.Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def AtrAveragePeriod(self):
        return self._pAtrAveragePeriod.Value

    @AtrAveragePeriod.setter
    def AtrAveragePeriod(self, value):
        self._pAtrAveragePeriod.Value = value

    @property
    def VolumePeriod(self):
        return self._pVolumePeriod.Value

    @VolumePeriod.setter
    def VolumePeriod(self, value):
        self._pVolumePeriod.Value = value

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
        self._previous_fast = None
        self._previous_slow = None

    def OnReseted(self):
        super(eth_usdt_ema_crossover_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(eth_usdt_ema_crossover_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.FastEmaPeriod, self.SlowEmaPeriod, self.TrendEmaPeriod, self.RsiPeriod, self.AtrPeriod, self.AtrAveragePeriod, self.VolumePeriod)*3+8)
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaPeriod
        self._trend = ExponentialMovingAverage()
        self._trend.Length = self.TrendEmaPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._atrAverage = SimpleMovingAverage()
        self._atrAverage.Length = self.AtrAveragePeriod
        self._volume = SimpleMovingAverage()
        self._volume.Length = self.VolumePeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)
            self._plot(area, self._trend)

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
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        trend = self._candle_value(self._trend, candle)
        rsi = self._candle_value(self._rsi, candle)
        atr = self._candle_value(self._atr, candle)
        atr_average = self._number_value(self._atrAverage, atr, candle.OpenTime) if self._atr.IsFormed else 0
        volume = self._number_value(self._volume, candle.TotalVolume, candle.OpenTime)
        old_fast, old_slow = self._previous_fast, self._previous_slow
        if self._fast.IsFormed and self._slow.IsFormed:
            self._previous_fast, self._previous_slow = fast, slow
        if not all(x.IsFormed for x in (self._fast, self._slow, self._trend, self._rsi, self._atr, self._atrAverage, self._volume)) or old_fast is None or old_slow is None or not self._can_trade:
            return
        common = atr > atr_average and float(candle.TotalVolume) > volume
        if common and old_fast <= old_slow and fast > slow and float(candle.ClosePrice) > trend and rsi > 30:
            self._apply_target(self.Volume)
        elif common and old_fast >= old_slow and fast < slow and float(candle.ClosePrice) < trend and rsi < 70:
            self._apply_target(Decimal.Negate(self.Volume))

    def CreateClone(self):
        return eth_usdt_ema_crossover_strategy()
