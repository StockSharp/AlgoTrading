import clr

clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")

from System import DateTime, TimeSpan, ValueTuple, ArgumentException
from StockSharp.Messages import DataType, CandleStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy


class equivolume_overlay_volume_bars_strategy(Strategy):
    def __init__(self):
        super(equivolume_overlay_volume_bars_strategy, self).__init__()
        self._volume_period = self.Param("VolumePeriod", 20).SetGreaterThanZero().SetDisplay("Volume Period", "Number of displayed bars and volume-average period", "Volume")
        self._candle_type = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle time frame", "General")
        self._candles = []
        self._last_time = DateTime.MinValue

    @property
    def VolumePeriod(self):
        return self._volume_period.Value

    @VolumePeriod.setter
    def VolumePeriod(self, value):
        self._volume_period.Value = value

    @property
    def CandleType(self):
        return self._candle_type.Value

    @CandleType.setter
    def CandleType(self, value):
        self._candle_type.Value = value

    @property
    def LastVolumeAverage(self):
        return sum(float(c.TotalVolume) for c in self._candles)/len(self._candles) if self._candles else 0.0

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(equivolume_overlay_volume_bars_strategy, self).OnReseted()
        self._candles = []
        self._last_time = DateTime.MinValue

    def OnStarted2(self, time):
        super(equivolume_overlay_volume_bars_strategy, self).OnStarted2(time)
        self._candles = []
        self._last_time = DateTime.MinValue
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(lambda candle: self.AcceptCandle(candle)).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)

    def AcceptCandle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return False
        if candle.TotalVolume < 0 or candle.HighPrice < candle.LowPrice:
            raise ArgumentException("Volume and price range must be nonnegative.")
        self._last_time = candle.OpenTime
        self._candles.append(candle)
        while len(self._candles) > self.VolumePeriod:
            self._candles.pop(0)
        return True

    def GetBoxes(self):
        if not self._candles:
            return []
        volume = sum(float(c.TotalVolume) for c in self._candles)
        high = max(float(c.HighPrice) for c in self._candles)
        low = min(float(c.LowPrice) for c in self._candles)
        span = high-low
        left = 0.0
        result = []
        for candle in self._candles:
            width = 1000*float(candle.TotalVolume)/volume if volume > 0 else 1000.0/len(self._candles)
            y = 600*(high-float(candle.HighPrice))/span if span > 0 else 300
            height = 600*(float(candle.HighPrice)-float(candle.LowPrice))/span if span > 0 else 0
            side = 1 if candle.ClosePrice > candle.OpenPrice else -1 if candle.ClosePrice < candle.OpenPrice else 0
            result.append([left, y, width, height, side])
            left += width
        return result

    def RenderSvg(self):
        result = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 600">']
        for x, y, width, height, side in self.GetBoxes():
            color = "#238443" if side > 0 else "#cb181d" if side < 0 else "#737373"
            result.append('<rect x="{:.12g}" y="{:.12g}" width="{:.12g}" height="{:.12g}" fill="{}"/>'.format(x, y, width, height, color))
        return "".join(result)+"</svg>"

    def CreateClone(self):
        return equivolume_overlay_volume_bars_strategy()
