import clr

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
from StockSharp.Algo.Indicators import RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class divergence_indicator_any_oscillator_strategy(Strategy):
    """Divergence Indicator Any Oscillator trading rules."""

    def __init__(self):
        super(divergence_indicator_any_oscillator_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["PivotLeft"] = self.Param("PivotLeft", 5).SetDisplay("PivotLeft", "PivotLeft calculation length.", "Parameters")
        self._settings["PivotRight"] = self.Param("PivotRight", 5).SetDisplay("PivotRight", "PivotRight calculation length.", "Parameters")
        self._settings["MinRange"] = self.Param("MinRange", 5).SetDisplay("MinRange", "MinRange calculation length.", "Parameters")
        self._settings["MaxRange"] = self.Param("MaxRange", 60).SetDisplay("MaxRange", "MaxRange calculation length.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._settings["IsHiddenEnabled"] = self.Param("IsHiddenEnabled", True).SetDisplay("IsHiddenEnabled", "IsHiddenEnabled switch.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._indicators = {}
        self._pivots = []; self._last_low = self._last_high = None; self._pivot_index = 0

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def PivotLeft(self):
        return self._settings["PivotLeft"].Value

    @PivotLeft.setter
    def PivotLeft(self, value):
        self._settings["PivotLeft"].Value = value

    @property
    def PivotRight(self):
        return self._settings["PivotRight"].Value

    @PivotRight.setter
    def PivotRight(self, value):
        self._settings["PivotRight"].Value = value

    @property
    def MinRange(self):
        return self._settings["MinRange"].Value

    @MinRange.setter
    def MinRange(self, value):
        self._settings["MinRange"].Value = value

    @property
    def MaxRange(self):
        return self._settings["MaxRange"].Value

    @MaxRange.setter
    def MaxRange(self, value):
        self._settings["MaxRange"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def IsHiddenEnabled(self):
        return self._settings["IsHiddenEnabled"].Value

    @IsHiddenEnabled.setter
    def IsHiddenEnabled(self, value):
        self._settings["IsHiddenEnabled"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(divergence_indicator_any_oscillator_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._indicators = {}
        self._pivots = []; self._last_low = self._last_high = None; self._pivot_index = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.PivotLeft, self.PivotRight, self.MinRange, self.RsiLength) < 1 or self.MaxRange < self.MinRange:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(divergence_indicator_any_oscillator_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        rsi = self._rsi("rsi", self.RsiLength, candle.ClosePrice, candle.OpenTime)
        if rsi is None: return
        direction = self._divergence(candle, [rsi], self.PivotLeft, self.PivotRight, self.MinRange, self.MaxRange, 1, self.IsHiddenEnabled)
        if not self._can_trade(): return
        if direction > 0 and self.Position <= 0: self._move_to(self.Volume)
        elif direction < 0 and self.Position >= 0: self._move_to(-self.Volume)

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

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _divergence(self, candle, values, left, right, min_range, max_range, confirmations, hidden):
        self._pivots.append((candle, values, self._pivot_index)); self._pivot_index += 1
        if len(self._pivots) > left + right + 1: self._pivots.pop(0)
        if len(self._pivots) < left + right + 1: return 0
        p = self._pivots[left]; signal = 0
        if all(b[0].LowPrice > p[0].LowPrice for i, b in enumerate(self._pivots) if i != left):
            previous = self._last_low
            if previous is not None and min_range <= p[2] - previous[2] <= max_range:
                count = sum(1 for i, v in enumerate(p[1]) if p[0].LowPrice < previous[0].LowPrice and v > previous[1][i] or hidden and p[0].LowPrice > previous[0].LowPrice and v < previous[1][i])
                if count >= confirmations: signal = 1
            self._last_low = p
        if all(b[0].HighPrice < p[0].HighPrice for i, b in enumerate(self._pivots) if i != left):
            previous = self._last_high
            if previous is not None and min_range <= p[2] - previous[2] <= max_range:
                count = sum(1 for i, v in enumerate(p[1]) if p[0].HighPrice > previous[0].HighPrice and v < previous[1][i] or hidden and p[0].HighPrice < previous[0].HighPrice and v > previous[1][i])
                if count >= confirmations and signal == 0: signal = -1
            self._last_high = p
        return signal

    def CreateClone(self):
        return divergence_indicator_any_oscillator_strategy()
