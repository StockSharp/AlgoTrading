import clr

clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)
from StockSharp.Charting import IChartElement
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security

class daily_play_ace_spectrum_strategy(Strategy):
    """Daily Play Ace Spectrum with finalized data and explicit inputs."""

    def __init__(self):
        super(daily_play_ace_spectrum_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["LookbackPeriod"] = self.Param("LookbackPeriod", 20).SetDisplay("LookbackPeriod", "LookbackPeriod calculation length.", "Parameters")
        self._last_time = DateTime.MinValue; self._opens = []; self._starts = []; self._lines = []; self._area = None
        self._end_time = DateTime.MinValue; self._end_price = Decimal(0)

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def LookbackPeriod(self):
        return self._settings["LookbackPeriod"].Value

    @LookbackPeriod.setter
    def LookbackPeriod(self, value):
        self._settings["LookbackPeriod"].Value = value

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(daily_play_ace_spectrum_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue; self._opens = []; self._starts = []
        self._end_time = DateTime.MinValue; self._end_price = Decimal(0)
        if self._area is not None and self.GetChart() is not None: self.GetChart().RemoveArea(self._area)
        self._area = None; self._lines = []

    def OnStarted2(self, time):
        self._validate()
        super(daily_play_ace_spectrum_strategy, self).OnStarted2(time)
        self.SubscribeCandles(self.CandleType).Bind(lambda c: self.Evaluate(c)).Start()

    @property
    def LineCount(self):
        return len(self._starts)

    @property
    def EndTime(self):
        return self._end_time

    @property
    def EndPrice(self):
        return self._end_price

    def GetStartTime(self, index):
        return self._starts[index][0]

    def GetStartPrice(self, index):
        return self._starts[index][1]

    def Evaluate(self, candle):
        self._validate()
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time: return False
        self._last_time = candle.OpenTime; self._starts = self._opens[-self.LookbackPeriod:]
        self._end_time = candle.OpenTime; self._end_price = candle.OpenPrice
        self._opens.append((candle.OpenTime, candle.OpenPrice))
        if len(self._opens) > self.LookbackPeriod: self._opens.pop(0)
        chart = self.GetChart()
        if chart is not None and self.LineCount > 0:
            if self._area is None: self._area = self.CreateChartArea()
            while len(self._lines) < self.LineCount:
                line = chart.CreateLineElement(); chart.AddElement(self._area, line); self._lines.append(line)
            chart.Reset(Array[IChartElement](self._lines)); data = chart.CreateData()
            for i, start in enumerate(self._starts):
                data.Group(start[0]).Add(self._lines[i], float(start[1]), float("nan"))
                data.Group(self.EndTime).Add(self._lines[i], float(self.EndPrice), float("nan"))
            chart.Draw(data)
        return self.LineCount > 0

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.LookbackPeriod < 1: raise InvalidOperationException("A positive candle interval and open-price lookback are required.")

    def CreateClone(self):
        return daily_play_ace_spectrum_strategy()
