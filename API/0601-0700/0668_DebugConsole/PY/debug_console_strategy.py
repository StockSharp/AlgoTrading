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

class debug_console_strategy(Strategy):
    """Debug Console Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(debug_console_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["MaxMessages"] = self.Param("MaxMessages", 100).SetDisplay("MaxMessages", "MaxMessages calculation length.", "Parameters")
        self._settings["IsIntrabarEnabled"] = self.Param("IsIntrabarEnabled", False).SetDisplay("IsIntrabarEnabled", "IsIntrabarEnabled switch.", "Parameters")
        self._messages = []; self._last_finished = DateTime.MinValue

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def MaxMessages(self):
        return self._settings["MaxMessages"].Value

    @MaxMessages.setter
    def MaxMessages(self, value):
        self._settings["MaxMessages"].Value = value

    @property
    def IsIntrabarEnabled(self):
        return self._settings["IsIntrabarEnabled"].Value

    @IsIntrabarEnabled.setter
    def IsIntrabarEnabled(self, value):
        self._settings["IsIntrabarEnabled"].Value = value

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(debug_console_strategy, self).OnReseted()
        self._messages = []; self._last_finished = DateTime.MinValue

    def OnStarted2(self, time):
        self._validate()
        super(debug_console_strategy, self).OnStarted2(time)
        self.SubscribeCandles(self.CandleType).Bind(lambda c: self.Evaluate(c)).Start()

    @property
    def MessageCount(self):
        return len(self._messages)

    def GetMessage(self, index):
        return self._messages[index]

    def WriteMessage(self, message):
        if message is None: raise InvalidOperationException("A console message cannot be null.")
        self._validate(); self._messages.append(message)
        if len(self._messages) > self.MaxMessages: self._messages.pop(0)
        self.AddInfoLog("{0}", message)

    def Evaluate(self, candle):
        self._validate()
        if candle.OpenTime <= self._last_finished or (candle.State != CandleStates.Finished and not self.IsIntrabarEnabled): return False
        if candle.State == CandleStates.Finished: self._last_finished = candle.OpenTime
        self.WriteMessage("{0} {1} O={2} H={3} L={4} C={5}".format(candle.OpenTime.ToString("O"), candle.State, candle.OpenPrice, candle.HighPrice, candle.LowPrice, candle.ClosePrice))
        return True

    def _validate(self):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.MaxMessages < 1: raise InvalidOperationException("A positive candle interval and console capacity are required.")

    def CreateClone(self):
        return debug_console_strategy()
