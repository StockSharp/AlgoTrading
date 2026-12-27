import clr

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
from StockSharp.Algo.Indicators import AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class data_chart_strategy(Strategy):
    """Data Chart Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(data_chart_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["DisplacementPeriod"] = self.Param("DisplacementPeriod", 20).SetDisplay("DisplacementPeriod", "DisplacementPeriod calculation length.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "AtrLength calculation length.", "Parameters")
        self._settings["MaxSamples"] = self.Param("MaxSamples", 500).SetDisplay("MaxSamples", "MaxSamples calculation length.", "Parameters")
        self._settings["Normalization"] = self.Param("Normalization", UnitTypes.Percent).SetDisplay("Normalization", "Percent displacement or ATR multiples (Absolute).", "Parameters")
        self._last_time = DateTime.MinValue; self._atr = None; self._prices = []; self._samples = []

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def DisplacementPeriod(self):
        return self._settings["DisplacementPeriod"].Value

    @DisplacementPeriod.setter
    def DisplacementPeriod(self, value):
        self._settings["DisplacementPeriod"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def MaxSamples(self):
        return self._settings["MaxSamples"].Value

    @MaxSamples.setter
    def MaxSamples(self, value):
        self._settings["MaxSamples"].Value = value

    @property
    def Normalization(self):
        return self._settings["Normalization"].Value

    @Normalization.setter
    def Normalization(self, value):
        self._settings["Normalization"].Value = value

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(data_chart_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue; self._atr = None; self._prices = []; self._samples = []

    def OnStarted2(self, time):
        self._validate()
        super(data_chart_strategy, self).OnStarted2(time)
        self.SubscribeCandles(self.CandleType).Bind(lambda c: self.Evaluate(c)).Start()

    @property
    def SampleCount(self):
        return len(self._samples)

    def GetSample(self, index):
        return self._samples[index]

    def Evaluate(self, candle):
        self._validate()
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time: return None
        self._last_time = candle.OpenTime
        if self._atr is None:
            self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        self._prices.append(candle.ClosePrice)
        if len(self._prices) <= self.DisplacementPeriod: return None
        previous = self._prices.pop(0)
        if self.Normalization == UnitTypes.Percent:
            if previous <= 0: return None
            normalized = Decimal(100) * (candle.ClosePrice / previous - Decimal(1))
        else:
            if not self._atr.IsFormed or value.IsEmpty: return None
            atr = value.GetValue[Decimal](None)
            if atr <= 0: return None
            normalized = (candle.ClosePrice - previous) / atr
        self._samples.append(normalized)
        if len(self._samples) > self.MaxSamples: self._samples.pop(0)
        return normalized

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.DisplacementPeriod < 1 or self.AtrLength < 1 or self.MaxSamples < 1 or self.Normalization not in (UnitTypes.Percent, UnitTypes.Absolute):
            raise InvalidOperationException("Positive periods, sample capacity and Percent or Absolute (ATR) normalization are required.")

    def CreateClone(self):
        return data_chart_strategy()
