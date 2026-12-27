import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class auto_fibo_gann_fan_retracements_strategy(Strategy):
    def __init__(self):
        super(auto_fibo_gann_fan_retracements_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pChannelLength = self.Param("ChannelLength", 20).SetDisplay("Channel Length", "Channel Length", "Strategy")
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def ChannelLength(self):
        return int(self._pChannelLength.Value)

    @ChannelLength.setter
    def ChannelLength(self, value):
        self._pChannelLength.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._bars = []
        self._high = self._low = None
        self._index = -1
        self._fibonacci = Array[Decimal]([])
        self._gann = Array[Decimal]([])

    def OnReseted(self):
        super(auto_fibo_gann_fan_retracements_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(auto_fibo_gann_fan_retracements_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.ChannelLength < 2:
            raise InvalidOperationException("At least two observations are required to detect swing extrema.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._index += 1
        self._bars.append((self._index, float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._bars) > self.ChannelLength:
            self._bars.pop(0)
        if len(self._bars) < self.ChannelLength:
            return
        if float(candle.HighPrice) >= max(bar[1] for bar in self._bars):
            self._high = (self._index, float(candle.HighPrice))
        if float(candle.LowPrice) <= min(bar[2] for bar in self._bars):
            self._low = (self._index, float(candle.LowPrice))
        if self._high is None or self._low is None or self._high[0] == self._low[0]:
            return
        first, last = sorted((self._high, self._low), key=lambda point: point[0])
        span = last[1] - first[1]
        self._fibonacci = Array[Decimal]([Decimal(last[1] - span * ratio) for ratio in (0.0, 0.236, 0.382, 0.5, 0.618, 0.786, 1.0)])
        slope = span / (last[0] - first[0])
        self._gann = Array[Decimal]([Decimal(last[1] + slope * ratio * (self._index - last[0] + 1)) for ratio in (0.125, 0.25, 1.0 / 3.0, 0.5, 1.0, 2.0, 3.0, 4.0, 8.0)])
        self.LogInfo("Fibonacci: {0}; Gann: {1}", str(list(self._fibonacci)), str(list(self._gann)))

    @property
    def FibonacciLevels(self):
        return self._fibonacci

    @property
    def GannLevels(self):
        return self._gann

    def CreateClone(self):
        return auto_fibo_gann_fan_retracements_strategy()
