import clr
clr.AddReference("Ecng.Logging")
import Ecng.Logging
clr.ImportExtensions(Ecng.Logging)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Messages import Extensions as MessageExtensions

class correlation_matrix_heatmap_strategy(Strategy):
    """Correlation Matrix Heatmap Strategy"""

    def __init__(self):
        super(correlation_matrix_heatmap_strategy, self).__init__()
        self._settings = {}
        self._settings["Securities"] = self.Param[Array[Security]]("Securities", Array[Security]([])).SetDisplay("Securities", "Up to seven selected securities; empty selects the primary.", "Parameters")
        self._settings["SmoothingLength"] = self.Param("SmoothingLength", 5).SetDisplay("SmoothingLength", "Per-security close SMA window.", "Parameters")
        self._settings["CorrelationLength"] = self.Param("CorrelationLength", 20).SetDisplay("CorrelationLength", "Synchronized smoothed-price correlation window.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._prices = {}
        self._times = {}
        self._latest = {}
        self._samples = []
        self._matrix = {}
        self._time_correlations = {}
        self._last_sample_time = DateTime.MinValue
        self._snapshot_time = None

    @property
    def Securities(self):
        return self._settings["Securities"].Value

    @Securities.setter
    def Securities(self, value):
        self._settings["Securities"].Value = value

    @property
    def SmoothingLength(self):
        return self._settings["SmoothingLength"].Value

    @SmoothingLength.setter
    def SmoothingLength(self, value):
        self._settings["SmoothingLength"].Value = value

    @property
    def CorrelationLength(self):
        return self._settings["CorrelationLength"].Value

    @CorrelationLength.setter
    def CorrelationLength(self, value):
        self._settings["CorrelationLength"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def SnapshotTime(self):
        return self._snapshot_time

    def GetWorkingSecurities(self):
        return [(sec, self.CandleType) for sec in self._selections()]

    def OnReseted(self):
        super(correlation_matrix_heatmap_strategy, self).OnReseted()
        self._prices = {}; self._times = {}; self._latest = {}; self._samples = []
        self._matrix = {}; self._time_correlations = {}; self._last_sample_time = DateTime.MinValue; self._snapshot_time = None

    def OnStarted2(self, time):
        self._validate(); selected = self._selections(); super(correlation_matrix_heatmap_strategy, self).OnStarted2(time)
        for security in selected: self._subscribe(security)

    def _subscribe(self, security):
        self.SubscribeCandles(self.CandleType, True, security).Bind(lambda c: self.Evaluate(security, c)).Start()

    def Evaluate(self, security, candle):
        self._validate(); selected = self._selections()
        if not any(sec.Id.upper() == security.Id.upper() for sec in selected): raise InvalidOperationException("The security is not selected.")
        key = security.Id.upper()
        if candle.State != CandleStates.Finished or candle.SecurityId != MessageExtensions.ToSecurityId(security.Id, None) or (key in self._times and candle.OpenTime <= self._times[key]): return False
        self._times[key] = candle.OpenTime
        prices = self._prices.setdefault(key, []); prices.append(candle.ClosePrice)
        if len(prices) > self.SmoothingLength: prices.pop(0)
        if len(prices) != self.SmoothingLength: return False
        self._latest[key] = (candle.OpenTime, sum(prices, Decimal(0)) / Decimal(len(prices)))
        keys = [sec.Id.upper() for sec in selected]
        if any(k not in self._latest or self._latest[k][0] != candle.OpenTime for k in keys) or candle.OpenTime <= self._last_sample_time: return False
        self._last_sample_time = candle.OpenTime
        self._samples.append((candle.OpenTime, [self._latest[k][1] for k in keys]))
        if len(self._samples) > self.CorrelationLength: self._samples.pop(0)
        if len(self._samples) != self.CorrelationLength: return False
        times = [(r[0] - self._samples[0][0]).TotalSeconds for r in self._samples]
        self._matrix = {}; self._time_correlations = {}
        for i, left in enumerate(keys):
            x = [float(r[1][i]) for r in self._samples]
            self._time_correlations[left] = self._correlate(times, x)
            self.AddInfoLog("UTC time correlation {0}: {1}", left, self._format(self._time_correlations[left]))
            for j, right in enumerate(keys):
                self._matrix[(left, right)] = self._correlate(x, [float(r[1][j]) for r in self._samples])
                self.AddInfoLog("Correlation {0}/{1}: {2}", left, right, self._format(self._matrix[(left, right)]))
        self._snapshot_time = candle.OpenTime
        return True

    def GetCorrelation(self, left, right):
        return self._matrix.get((left.Id.upper(), right.Id.upper()))

    def GetTimeCorrelation(self, security):
        return self._time_correlations.get(security.Id.upper())

    def _format(self, value):
        return "undefined" if value is None else "{:.6f}".format(value)

    def _correlate(self, x, y):
        xm = sum(x) / len(x); ym = sum(y) / len(y); xx = yy = xy = 0.0
        for a, b in zip(x, y):
            dx, dy = a - xm, b - ym
            xx += dx * dx; yy += dy * dy; xy += dx * dy
        return max(-1.0, min(1.0, xy / Math.Sqrt(xx * yy))) if xx > 0 and yy > 0 else None

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.SmoothingLength < 1 or self.CorrelationLength < 2:
            raise InvalidOperationException("A positive candle interval, smoothing length and correlation length of at least two are required.")

    def _selections(self):
        if self.Securities is None: raise InvalidOperationException("Securities cannot be null; an empty selection uses the primary security.")
        selected = list(self.Securities) if len(self.Securities) else [self.Security]
        if len(selected) > 7 or any(sec is None or not sec.Id or not sec.Id.strip() for sec in selected):
            raise InvalidOperationException("Select one to seven securities with distinct nonempty IDs.")
        if len(set(sec.Id.upper() for sec in selected)) != len(selected):
            raise InvalidOperationException("Select one to seven securities with distinct nonempty IDs.")
        return selected

    def CreateClone(self):
        return correlation_matrix_heatmap_strategy()
