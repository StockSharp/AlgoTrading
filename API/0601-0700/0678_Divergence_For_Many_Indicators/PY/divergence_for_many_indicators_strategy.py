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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class divergence_for_many_indicators_strategy(Strategy):
    """Divergence For Many Indicators trading rules."""

    def __init__(self):
        super(divergence_for_many_indicators_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["RsiPeriod"] = self.Param("RsiPeriod", 14).SetDisplay("RsiPeriod", "RsiPeriod calculation length.", "Parameters")
        self._settings["MacdFastPeriod"] = self.Param("MacdFastPeriod", 12).SetDisplay("MacdFastPeriod", "MacdFastPeriod calculation length.", "Parameters")
        self._settings["MacdSlowPeriod"] = self.Param("MacdSlowPeriod", 26).SetDisplay("MacdSlowPeriod", "MacdSlowPeriod calculation length.", "Parameters")
        self._settings["MacdSignalPeriod"] = self.Param("MacdSignalPeriod", 9).SetDisplay("MacdSignalPeriod", "MacdSignalPeriod calculation length.", "Parameters")
        self._settings["MinDivergence"] = self.Param("MinDivergence", 2).SetDisplay("MinDivergence", "MinDivergence calculation length.", "Parameters")
        self._settings["PivotLeft"] = self.Param("PivotLeft", 3).SetDisplay("PivotLeft", "PivotLeft calculation length.", "Parameters")
        self._settings["PivotRight"] = self.Param("PivotRight", 3).SetDisplay("PivotRight", "PivotRight calculation length.", "Parameters")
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
    def RsiPeriod(self):
        return self._settings["RsiPeriod"].Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._settings["RsiPeriod"].Value = value

    @property
    def MacdFastPeriod(self):
        return self._settings["MacdFastPeriod"].Value

    @MacdFastPeriod.setter
    def MacdFastPeriod(self, value):
        self._settings["MacdFastPeriod"].Value = value

    @property
    def MacdSlowPeriod(self):
        return self._settings["MacdSlowPeriod"].Value

    @MacdSlowPeriod.setter
    def MacdSlowPeriod(self, value):
        self._settings["MacdSlowPeriod"].Value = value

    @property
    def MacdSignalPeriod(self):
        return self._settings["MacdSignalPeriod"].Value

    @MacdSignalPeriod.setter
    def MacdSignalPeriod(self, value):
        self._settings["MacdSignalPeriod"].Value = value

    @property
    def MinDivergence(self):
        return self._settings["MinDivergence"].Value

    @MinDivergence.setter
    def MinDivergence(self, value):
        self._settings["MinDivergence"].Value = value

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

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(divergence_for_many_indicators_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._indicators = {}
        self._pivots = []; self._last_low = self._last_high = None; self._pivot_index = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.RsiPeriod, self.MacdFastPeriod, self.MacdSignalPeriod, self.PivotLeft, self.PivotRight) < 1 or self.MacdSlowPeriod <= self.MacdFastPeriod or not 1 <= self.MinDivergence <= 2:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(divergence_for_many_indicators_strategy, self).OnStarted2(time)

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
        fast = self._ema("macdFast", self.MacdFastPeriod, candle.ClosePrice, candle.OpenTime); slow = self._ema("macdSlow", self.MacdSlowPeriod, candle.ClosePrice, candle.OpenTime)
        signal_ma = self._ema("macdSignal", self.MacdSignalPeriod, fast - slow, candle.OpenTime) if fast is not None and slow is not None else None
        rsi = self._rsi("rsi", self.RsiPeriod, candle.ClosePrice, candle.OpenTime)
        if signal_ma is None or rsi is None: return
        direction = self._divergence(candle, [rsi, fast - slow - signal_ma], self.PivotLeft, self.PivotRight, 1, 2147483647, self.MinDivergence, False)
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

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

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
        return divergence_for_many_indicators_strategy()
