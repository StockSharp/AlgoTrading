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


class ichimoku_volume_cluster_strategy(Strategy):
    def __init__(self):
        super(ichimoku_volume_cluster_strategy, self).__init__()
        self._pTenkanPeriod = self.Param("TenkanPeriod", 9).SetDisplay("Tenkan Period", "Tenkan Period", "Strategy")
        self._pKijunPeriod = self.Param("KijunPeriod", 26).SetDisplay("Kijun Period", "Kijun Period", "Strategy")
        self._pSenkouSpanBPeriod = self.Param("SenkouSpanBPeriod", 52).SetDisplay("Senkou Span BPeriod", "Senkou Span BPeriod", "Strategy")
        self._pVolumeAvgPeriod = self.Param("VolumeAvgPeriod", 20).SetDisplay("Volume Avg Period", "Volume Avg Period", "Strategy")
        self._pVolumeStdDevMultiplier = self.Param("VolumeStdDevMultiplier", 2.0).SetDisplay("Volume Std Dev Multiplier", "Volume Std Dev Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def TenkanPeriod(self):
        return int(self._pTenkanPeriod.Value)

    @TenkanPeriod.setter
    def TenkanPeriod(self, value):
        self._pTenkanPeriod.Value = value

    @property
    def KijunPeriod(self):
        return int(self._pKijunPeriod.Value)

    @KijunPeriod.setter
    def KijunPeriod(self, value):
        self._pKijunPeriod.Value = value

    @property
    def SenkouSpanBPeriod(self):
        return int(self._pSenkouSpanBPeriod.Value)

    @SenkouSpanBPeriod.setter
    def SenkouSpanBPeriod(self, value):
        self._pSenkouSpanBPeriod.Value = value

    @property
    def VolumeAvgPeriod(self):
        return int(self._pVolumeAvgPeriod.Value)

    @VolumeAvgPeriod.setter
    def VolumeAvgPeriod(self, value):
        self._pVolumeAvgPeriod.Value = value

    @property
    def VolumeStdDevMultiplier(self):
        return float(self._pVolumeStdDevMultiplier.Value)

    @VolumeStdDevMultiplier.setter
    def VolumeStdDevMultiplier(self, value):
        self._pVolumeStdDevMultiplier.Value = value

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
        pass

    def OnReseted(self):
        super(ichimoku_volume_cluster_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ichimoku_volume_cluster_strategy, self).OnStarted2(time)
        self._reset_state()
        self._cloud = Ichimoku()
        self._cloud.Tenkan.Length = self.TenkanPeriod
        self._cloud.Kijun.Length = self.KijunPeriod
        self._cloud.SenkouB.Length = self.SenkouSpanBPeriod
        self._volume_mean = SimpleMovingAverage()
        self._volume_mean.Length = self.VolumeAvgPeriod
        self._volume_deviation = StandardDeviation()
        self._volume_deviation.Length = self.VolumeAvgPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._cloud)
            self._plot(self.CreateChartArea(), self._volume_mean)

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
        result = process_candle(self._cloud,candle)
        mean = self._number_value(self._volume_mean,candle.TotalVolume,candle.OpenTime)
        deviation = self._number_value(self._volume_deviation,candle.TotalVolume,candle.OpenTime)
        if not self._cloud.IsFormed or not self._volume_mean.IsFormed or not self._volume_deviation.IsFormed or result.Tenkan is None or result.Kijun is None or result.SenkouA is None or result.SenkouB is None or not self._can_trade:
            return
        tenkan,kijun = float(result.Tenkan),float(result.Kijun)
        low,high = min(float(result.SenkouA),float(result.SenkouB)),max(float(result.SenkouA),float(result.SenkouB))
        price = float(candle.ClosePrice)
        spike = float(candle.TotalVolume) > mean+self.VolumeStdDevMultiplier*deviation
        side = 1 if spike and price > high and tenkan > kijun else -1 if spike and price < low and tenkan < kijun else 0
        if side != 0 and (self.Position == 0 or (self.Position > 0) != (side > 0)):
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        elif (price < low or price < kijun) if self.Position > 0 else (self.Position < 0 and (price > high or price > kijun)):
            self._apply_target(0)

    def CreateClone(self):
        return ichimoku_volume_cluster_strategy()
