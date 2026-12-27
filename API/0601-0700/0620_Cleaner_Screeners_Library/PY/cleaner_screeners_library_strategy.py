import clr
clr.AddReference("Ecng.Logging")
import Ecng.Logging
clr.ImportExtensions(Ecng.Logging)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Messages import Extensions as MessageExtensions
from StockSharp.Algo.Indicators import RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class cleaner_screeners_library_strategy(Strategy):
    """Cleaner Screeners Library"""

    def __init__(self):
        super(cleaner_screeners_library_strategy, self).__init__()
        self._settings = {}
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Per-security Wilder RSI length.", "Parameters")
        self._settings["StrongThreshold"] = self.Param("StrongThreshold", Decimal.Parse("70", CultureInfo.InvariantCulture)).SetDisplay("StrongThreshold", "RSI threshold for a strong rating.", "Parameters")
        self._settings["WeakThreshold"] = self.Param("WeakThreshold", Decimal.Parse("60", CultureInfo.InvariantCulture)).SetDisplay("WeakThreshold", "RSI threshold for a weak positive rating.", "Parameters")
        self._settings["Securities"] = self.Param[Array[Security]]("Securities", Array[Security]([])).SetDisplay("Securities", "Up to seven securities; empty selects the primary security.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._indicators = {}
        self._times = {}
        self._values = {}

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def StrongThreshold(self):
        return self._settings["StrongThreshold"].Value

    @StrongThreshold.setter
    def StrongThreshold(self, value):
        self._settings["StrongThreshold"].Value = value

    @property
    def WeakThreshold(self):
        return self._settings["WeakThreshold"].Value

    @WeakThreshold.setter
    def WeakThreshold(self, value):
        self._settings["WeakThreshold"].Value = value

    @property
    def Securities(self):
        return self._settings["Securities"].Value

    @Securities.setter
    def Securities(self, value):
        self._settings["Securities"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def GetWorkingSecurities(self):
        return [(sec, self.CandleType) for sec in self._selections()]

    def OnReseted(self):
        super(cleaner_screeners_library_strategy, self).OnReseted()
        self._indicators = {}; self._times = {}; self._values = {}

    def OnStarted2(self, time):
        self._validate(); selected = self._selections(); super(cleaner_screeners_library_strategy, self).OnStarted2(time)
        for security in selected: self._subscribe(security)

    def _subscribe(self, security):
        self.SubscribeCandles(self.CandleType, True, security).Bind(lambda c: self.Evaluate(security, c)).Start()

    def Evaluate(self, security, candle):
        self._validate()
        if not any(sec.Id.upper() == security.Id.upper() for sec in self._selections()): raise InvalidOperationException("The security is not selected.")
        key = security.Id.upper()
        if candle.State != CandleStates.Finished or candle.SecurityId != MessageExtensions.ToSecurityId(security.Id, None) or (key in self._times and candle.OpenTime <= self._times[key]): return None
        self._times[key] = candle.OpenTime
        if key not in self._indicators:
            indicator = RelativeStrengthIndex(); indicator.Length = self.RsiLength; self._indicators[key] = indicator
        indicator = self._indicators[key]
        observation = DecimalIndicatorValue(indicator, candle.ClosePrice, candle.OpenTime); observation.IsFinal = True
        result = indicator.Process(observation)
        if not indicator.IsFormed or result.IsEmpty: return None
        self._values[key] = result.GetValue[Decimal](None)
        self.AddInfoLog("{0}: RSI={1}; side={2}; strong={3}", security.Id, self._values[key], self.GetSignal(security), self.IsStrong(security))
        return self._values[key]

    def GetRsi(self, security):
        return self._values.get(security.Id.upper())

    def GetSignal(self, security):
        value = self.GetRsi(security)
        if value is None: return None
        return Sides.Buy if value >= self.WeakThreshold else Sides.Sell if value <= Decimal(100) - self.WeakThreshold else None

    def IsStrong(self, security):
        value = self.GetRsi(security)
        return value is not None and (value >= self.StrongThreshold or value <= Decimal(100) - self.StrongThreshold)

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.RsiLength < 1 or self.WeakThreshold <= 50 or self.StrongThreshold < self.WeakThreshold or self.StrongThreshold > 100:
            raise InvalidOperationException("A positive candle interval, RSI length and 50 < weak <= strong <= 100 thresholds are required.")

    def _selections(self):
        if self.Securities is None: raise InvalidOperationException("Securities cannot be null; an empty selection uses the primary security.")
        selected = list(self.Securities) if len(self.Securities) else [self.Security]
        if len(selected) > 7 or any(sec is None or not sec.Id or not sec.Id.strip() for sec in selected):
            raise InvalidOperationException("Select one to seven securities with distinct nonempty IDs.")
        if len(set(sec.Id.upper() for sec in selected)) != len(selected):
            raise InvalidOperationException("Select one to seven securities with distinct nonempty IDs.")
        return selected

    def CreateClone(self):
        return cleaner_screeners_library_strategy()
