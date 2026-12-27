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
from StockSharp.Algo.Indicators import IndicatorHelper
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class equivolume_bars_strategy(Strategy):
    def __init__(self):
        super(equivolume_bars_strategy, self).__init__()
        self._pLookback = self.Param("Lookback", 20).SetDisplay("Lookback", "Lookback", "Strategy")
        self._pVolumeThreshold = self.Param("VolumeThreshold", 0.1).SetDisplay("Volume Threshold", "Volume Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def Lookback(self):
        return self._pLookback.Value

    @Lookback.setter
    def Lookback(self, value):
        self._pLookback.Value = value

    @property
    def VolumeThreshold(self):
        return float(self._pVolumeThreshold.Value)

    @VolumeThreshold.setter
    def VolumeThreshold(self, value):
        self._pVolumeThreshold.Value = value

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
        super(equivolume_bars_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(equivolume_bars_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.Lookback, 1)*3+8)

        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bars.append(candle)
        if len(self._bars) > self._capacity:
            self._bars.pop(0)
        if len(self._bars) <= self.Lookback or not self._can_trade:
            return
        total = sum(float(b.TotalVolume) for b in self._bars[-self.Lookback-1:-1])
        ratio = float(candle.TotalVolume)/total if total > 0 else 0
        if self.Position != 0:
            if ratio < self.VolumeThreshold or self.Position > 0 and candle.ClosePrice < candle.OpenPrice or self.Position < 0 and candle.ClosePrice > candle.OpenPrice:
                self._apply_target(0)
            return
        if ratio > self.VolumeThreshold:
            side = 1 if candle.ClosePrice > candle.OpenPrice else -1 if candle.ClosePrice < candle.OpenPrice else 0
            if side != 0:
                self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def CreateClone(self):
        return equivolume_bars_strategy()
