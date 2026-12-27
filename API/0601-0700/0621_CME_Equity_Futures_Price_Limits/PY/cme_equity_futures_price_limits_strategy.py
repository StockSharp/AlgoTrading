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

class cme_equity_futures_price_limits_strategy(Strategy):
    """CME Equity Futures Price Limits"""

    def __init__(self):
        super(cme_equity_futures_price_limits_strategy, self).__init__()
        self._settings = {}
        self._settings["ManualReference"] = self.Param("ManualReference", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("ManualReference", "Manual reference price; zero enables daily capture.", "Parameters")
        self._settings["ShowLimitDownLevels"] = self.Param("ShowLimitDownLevels", True).SetDisplay("ShowLimitDownLevels", "Publish the additional downside levels.", "Parameters")
        self._settings["OffsetHour"] = self.Param("OffsetHour", 0).SetDisplay("OffsetHour", "UTC hour of the first eligible daily reference candle.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._date = None
        self._reference = None
        self._reference_time = None

    @property
    def ManualReference(self):
        return self._settings["ManualReference"].Value

    @ManualReference.setter
    def ManualReference(self, value):
        self._settings["ManualReference"].Value = value

    @property
    def IsLimitDownLevelsShown(self):
        return self._settings["ShowLimitDownLevels"].Value

    @IsLimitDownLevelsShown.setter
    def IsLimitDownLevelsShown(self, value):
        self._settings["ShowLimitDownLevels"].Value = value

    @property
    def OffsetHour(self):
        return self._settings["OffsetHour"].Value

    @OffsetHour.setter
    def OffsetHour(self, value):
        self._settings["OffsetHour"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def ReferencePrice(self):
        return self._reference

    @property
    def ReferenceTime(self):
        return self._reference_time

    @property
    def LimitUp5(self):
        return self._reference * Decimal.Parse("1.05", CultureInfo.InvariantCulture) if self._reference is not None else None

    @property
    def LimitDown5(self):
        return self._reference * Decimal.Parse("0.95", CultureInfo.InvariantCulture) if self._reference is not None else None

    @property
    def LimitDown7(self):
        return self._reference * Decimal.Parse("0.93", CultureInfo.InvariantCulture) if self.IsLimitDownLevelsShown and self._reference is not None else None

    @property
    def LimitDown13(self):
        return self._reference * Decimal.Parse("0.87", CultureInfo.InvariantCulture) if self.IsLimitDownLevelsShown and self._reference is not None else None

    @property
    def LimitDown20(self):
        return self._reference * Decimal.Parse("0.80", CultureInfo.InvariantCulture) if self.IsLimitDownLevelsShown and self._reference is not None else None

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(cme_equity_futures_price_limits_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue; self._date = None; self._reference = self._reference_time = None

    def OnStarted2(self, time):
        self._validate(); super(cme_equity_futures_price_limits_strategy, self).OnStarted2(time)
        self.SubscribeCandles(self.CandleType).Bind(lambda c: self.Evaluate(c)).Start()

    def Evaluate(self, candle):
        self._validate()
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time: return None
        self._last_time = candle.OpenTime
        if self._date != candle.OpenTime.Date: self._date = candle.OpenTime.Date; self._reference = self._reference_time = None
        if (self.ManualReference > 0 and self._reference != self.ManualReference) or (self._reference is None and candle.OpenTime.Hour >= self.OffsetHour):
            self._reference = self.ManualReference if self.ManualReference > 0 else candle.ClosePrice
            self._reference_time = candle.OpenTime
            self.AddInfoLog("UTC reference {0}: {1}; +5%={2}; -5%={3}", self._reference_time, self._reference, self.LimitUp5, self.LimitDown5)
            if self.IsLimitDownLevelsShown: self.AddInfoLog("Downside levels: -7%={0}; -13%={1}; -20%={2}", self.LimitDown7, self.LimitDown13, self.LimitDown20)
        return self._reference

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.ManualReference < 0 or self.OffsetHour < 0 or self.OffsetHour > 23:
            raise InvalidOperationException("A positive candle interval, nonnegative manual reference and UTC hour in [0,23] are required.")

    def CreateClone(self):
        return cme_equity_futures_price_limits_strategy()
