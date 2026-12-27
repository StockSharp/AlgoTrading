import clr
clr.AddReference("Ecng.Logging")
import Ecng.Logging
clr.ImportExtensions(Ecng.Logging)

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
from StockSharp.Messages import Extensions as MessageExtensions

class correlation_arrays_strategy(Strategy):
    """Correlation Arrays Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(correlation_arrays_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["LookbackPeriod"] = self.Param("LookbackPeriod", 100).SetDisplay("LookbackPeriod", "LookbackPeriod calculation length.", "Parameters")
        self._settings["PositiveWeak"] = self.Param("PositiveWeak", Decimal.Parse("0.3", CultureInfo.InvariantCulture)).SetDisplay("PositiveWeak", "PositiveWeak threshold.", "Parameters")
        self._settings["PositiveMedium"] = self.Param("PositiveMedium", Decimal.Parse("0.5", CultureInfo.InvariantCulture)).SetDisplay("PositiveMedium", "PositiveMedium threshold.", "Parameters")
        self._settings["PositiveStrong"] = self.Param("PositiveStrong", Decimal.Parse("0.7", CultureInfo.InvariantCulture)).SetDisplay("PositiveStrong", "PositiveStrong threshold.", "Parameters")
        self._settings["NegativeWeak"] = self.Param("NegativeWeak", Decimal.Parse("-0.3", CultureInfo.InvariantCulture)).SetDisplay("NegativeWeak", "NegativeWeak threshold.", "Parameters")
        self._settings["NegativeMedium"] = self.Param("NegativeMedium", Decimal.Parse("-0.5", CultureInfo.InvariantCulture)).SetDisplay("NegativeMedium", "NegativeMedium threshold.", "Parameters")
        self._settings["NegativeStrong"] = self.Param("NegativeStrong", Decimal.Parse("-0.7", CultureInfo.InvariantCulture)).SetDisplay("NegativeStrong", "NegativeStrong threshold.", "Parameters")
        self._settings["Securities"] = self.Param[Array[Security]]("Securities", Array[Security]([])).SetDisplay("Securities", "One to six unique securities; empty selects the strategy security.", "Parameters")
        self._times = {}; self._latest = {}; self._samples = []; self._matrix = {}
        self._last_sample_time = DateTime.MinValue; self._snapshot_time = None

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

    @property
    def PositiveWeak(self):
        return self._settings["PositiveWeak"].Value

    @PositiveWeak.setter
    def PositiveWeak(self, value):
        self._settings["PositiveWeak"].Value = value

    @property
    def PositiveMedium(self):
        return self._settings["PositiveMedium"].Value

    @PositiveMedium.setter
    def PositiveMedium(self, value):
        self._settings["PositiveMedium"].Value = value

    @property
    def PositiveStrong(self):
        return self._settings["PositiveStrong"].Value

    @PositiveStrong.setter
    def PositiveStrong(self, value):
        self._settings["PositiveStrong"].Value = value

    @property
    def NegativeWeak(self):
        return self._settings["NegativeWeak"].Value

    @NegativeWeak.setter
    def NegativeWeak(self, value):
        self._settings["NegativeWeak"].Value = value

    @property
    def NegativeMedium(self):
        return self._settings["NegativeMedium"].Value

    @NegativeMedium.setter
    def NegativeMedium(self, value):
        self._settings["NegativeMedium"].Value = value

    @property
    def NegativeStrong(self):
        return self._settings["NegativeStrong"].Value

    @NegativeStrong.setter
    def NegativeStrong(self, value):
        self._settings["NegativeStrong"].Value = value

    @property
    def Securities(self):
        return self._settings["Securities"].Value

    @Securities.setter
    def Securities(self, value):
        self._settings["Securities"].Value = value

    @property
    def SnapshotTime(self):
        return self._snapshot_time

    def GetWorkingSecurities(self):
        return [(sec, self.CandleType) for sec in self._selections()]

    def OnReseted(self):
        super(correlation_arrays_strategy, self).OnReseted()
        self._times = {}; self._latest = {}; self._samples = []
        self._matrix = {}; self._last_sample_time = DateTime.MinValue; self._snapshot_time = None

    def OnStarted2(self, time):
        self._validate(); selected = self._selections(); super(correlation_arrays_strategy, self).OnStarted2(time)
        for security in selected: self._subscribe(security)

    def _subscribe(self, security):
        self.SubscribeCandles(self.CandleType, True, security).Bind(lambda c: self.Evaluate(security, c)).Start()

    def Evaluate(self, security, candle):
        self._validate(); selected = self._selections()
        if not any(sec.Id.upper() == security.Id.upper() for sec in selected): raise InvalidOperationException("The security is not selected.")
        key = security.Id.upper()
        if candle.State != CandleStates.Finished or candle.SecurityId != MessageExtensions.ToSecurityId(security.Id, None) or (key in self._times and candle.OpenTime <= self._times[key]): return False
        self._times[key] = candle.OpenTime
        self._latest[key] = (candle.OpenTime, candle.ClosePrice)
        keys = [sec.Id.upper() for sec in selected]
        if any(k not in self._latest or self._latest[k][0] != candle.OpenTime for k in keys) or candle.OpenTime <= self._last_sample_time: return False
        self._last_sample_time = candle.OpenTime
        self._samples.append((candle.OpenTime, [self._latest[k][1] for k in keys]))
        if len(self._samples) > self.LookbackPeriod: self._samples.pop(0)
        if len(self._samples) != self.LookbackPeriod: return False
        self._matrix = {}
        for i, left in enumerate(keys):
            x = [float(r[1][i]) for r in self._samples]
            for j, right in enumerate(keys):
                self._matrix[(left, right)] = self._correlate(x, [float(r[1][j]) for r in self._samples])
                self.AddInfoLog("Correlation {0}/{1}: {2}, level {3}", left, right, self._format(self._matrix[(left, right)]), self.GetLevel(selected[i], selected[j]))
        self._snapshot_time = candle.OpenTime
        return True

    def GetCorrelation(self, left, right):
        return self._matrix.get((left.Id.upper(), right.Id.upper()))

    def GetLevel(self, left, right):
        value = self.GetCorrelation(left, right)
        if value is None: return None
        return 3 if value >= float(self.PositiveStrong) else 2 if value >= float(self.PositiveMedium) else 1 if value >= float(self.PositiveWeak) else -3 if value <= float(self.NegativeStrong) else -2 if value <= float(self.NegativeMedium) else -1 if value <= float(self.NegativeWeak) else 0

    def _format(self, value):
        return "undefined" if value is None else "{:.6f}".format(value)

    def _correlate(self, x, y):
        xm = sum(x) / len(x); ym = sum(y) / len(y); xx = yy = xy = 0.0
        for a, b in zip(x, y):
            dx, dy = a - xm, b - ym
            xx += dx * dx; yy += dy * dy; xy += dx * dy
        return max(-1.0, min(1.0, xy / Math.Sqrt(xx * yy))) if xx > 0 and yy > 0 else None

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.LookbackPeriod < 2 or not (0 < self.PositiveWeak < self.PositiveMedium < self.PositiveStrong <= 1) or not (-1 <= self.NegativeStrong < self.NegativeMedium < self.NegativeWeak < 0):
            raise InvalidOperationException("A positive candle interval, lookback of at least two and ordered correlation thresholds in [-1,1] are required.")

    def _selections(self):
        if self.Securities is None: raise InvalidOperationException("Securities cannot be null; an empty selection uses the primary security.")
        selected = list(self.Securities) if len(self.Securities) else [self.Security]
        if len(selected) > 6 or any(sec is None or not sec.Id or not sec.Id.strip() for sec in selected):
            raise InvalidOperationException("Select one to six securities with distinct nonempty IDs.")
        if len(set(sec.Id.upper() for sec in selected)) != len(selected):
            raise InvalidOperationException("Select one to six securities with distinct nonempty IDs.")
        return selected


    def CreateClone(self):
        return correlation_arrays_strategy()
