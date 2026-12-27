import clr

clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class dynamic_dots_dashboard_strategy(Strategy):
    """Dynamic Dots Dashboard trading rules."""

    def __init__(self):
        super(dynamic_dots_dashboard_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["TenkanLength"] = self.Param("TenkanLength", 9).SetDisplay("TenkanLength", "TenkanLength calculation length.", "Parameters")
        self._settings["KijunLength"] = self.Param("KijunLength", 26).SetDisplay("KijunLength", "KijunLength calculation length.", "Parameters")
        self._settings["SenkouLength"] = self.Param("SenkouLength", 52).SetDisplay("SenkouLength", "SenkouLength calculation length.", "Parameters")
        self._settings["Displacement"] = self.Param("Displacement", 26).SetDisplay("Displacement", "Displacement calculation length.", "Parameters")
        self._settings["ZeroLagFastLength"] = self.Param("ZeroLagFastLength", 10).SetDisplay("ZeroLagFastLength", "ZeroLagFastLength calculation length.", "Parameters")
        self._settings["ZeroLagSlowLength"] = self.Param("ZeroLagSlowLength", 30).SetDisplay("ZeroLagSlowLength", "ZeroLagSlowLength calculation length.", "Parameters")
        self._score_line = None
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self.DashboardScore = 0
        self._indicators = {}
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def TenkanLength(self):
        return self._settings["TenkanLength"].Value

    @TenkanLength.setter
    def TenkanLength(self, value):
        self._settings["TenkanLength"].Value = value

    @property
    def KijunLength(self):
        return self._settings["KijunLength"].Value

    @KijunLength.setter
    def KijunLength(self, value):
        self._settings["KijunLength"].Value = value

    @property
    def SenkouLength(self):
        return self._settings["SenkouLength"].Value

    @SenkouLength.setter
    def SenkouLength(self, value):
        self._settings["SenkouLength"].Value = value

    @property
    def Displacement(self):
        return self._settings["Displacement"].Value

    @Displacement.setter
    def Displacement(self, value):
        self._settings["Displacement"].Value = value

    @property
    def ZeroLagFastLength(self):
        return self._settings["ZeroLagFastLength"].Value

    @ZeroLagFastLength.setter
    def ZeroLagFastLength(self, value):
        self._settings["ZeroLagFastLength"].Value = value

    @property
    def ZeroLagSlowLength(self):
        return self._settings["ZeroLagSlowLength"].Value

    @ZeroLagSlowLength.setter
    def ZeroLagSlowLength(self, value):
        self._settings["ZeroLagSlowLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dynamic_dots_dashboard_strategy, self).OnReseted()
        self._score_line = None
        self._last_time = DateTime.MinValue
        self._pending = None
        self.DashboardScore = 0
        self._indicators = {}
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.TenkanLength, self.KijunLength, self.SenkouLength, self.ZeroLagFastLength, self.ZeroLagSlowLength) < 1 or self.Displacement < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dynamic_dots_dashboard_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._score_line = self.GetChart().CreateLineElement()
            self.GetChart().AddElement(self.CreateChartArea(), self._score_line)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        length = max(self.TenkanLength, self.KijunLength, self.SenkouLength); highs = self._window("high", candle.HighPrice, length); lows = self._window("low", candle.LowPrice, length)
        lag1 = (self.ZeroLagFastLength - 1) // 2; lag2 = (self.ZeroLagSlowLength - 1) // 2; prices = self._window("lag", candle.ClosePrice, max(lag1, lag2) + 1)
        first = self._ema("zero1", self.ZeroLagFastLength, Decimal(2) * candle.ClosePrice - prices[-1 - lag1], candle.OpenTime) if len(prices) > lag1 else None; second = self._ema("zero2", self.ZeroLagSlowLength, Decimal(2) * candle.ClosePrice - prices[-1 - lag2], candle.OpenTime) if len(prices) > lag2 else None
        if len(highs) < length: return
        def mid(n): return (max(highs[-n:]) + min(lows[-n:])) / Decimal(2)
        a = self._window("spanA", (mid(self.TenkanLength) + mid(self.KijunLength)) / Decimal(2), self.Displacement + 1); b = self._window("spanB", mid(self.SenkouLength), self.Displacement + 1)
        if first is None or second is None or len(a) < self.Displacement + 1: return
        cloud = 1 if candle.ClosePrice > max(a[0], b[0]) else -1 if candle.ClosePrice < min(a[0], b[0]) else 0
        self.DashboardScore = cloud + Math.Sign(candle.ClosePrice - first) + Math.Sign(candle.ClosePrice - second)
        if self._score_line is not None:
            chart = self.GetChart(); data = chart.CreateData(); data.Group(candle.OpenTime).Add(self._score_line, float(self.DashboardScore), float('nan')); chart.Draw(data)
        if not self._can_trade(): return
        if self.DashboardScore > 0 and self.Position <= 0: self._move_to(self.Volume)
        elif self.DashboardScore < 0 and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed and not result.IsEmpty else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def CreateClone(self):
        return dynamic_dots_dashboard_strategy()
