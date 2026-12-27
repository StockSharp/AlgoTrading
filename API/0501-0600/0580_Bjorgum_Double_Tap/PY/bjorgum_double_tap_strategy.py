import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy

from enum import Enum


class _PivotKind(Enum):
    Low = "low"
    High = "high"

class bjorgum_double_tap_strategy(Strategy):
    """Trades confirmed double-top and double-bottom neckline crossings with frozen pattern-height risk levels."""

    def __init__(self):
        super(bjorgum_double_tap_strategy, self).__init__()
        self._settings = {}
        self._settings["PivotLength"] = self.Param("PivotLength", 50).SetDisplay("PivotLength", "Strict pivot confirmation requires this many bars on each side.", "Parameters")
        self._settings["PivotTolerancePercent"] = self.Param("PivotTolerancePercent", Decimal(15)).SetDisplay("PivotTolerancePercent", "Maximum difference between the two extrema as a percentage of pattern height.", "Parameters")
        self._settings["TargetFib"] = self.Param("TargetFib", Decimal(100)).SetDisplay("TargetFib", "Profit extension beyond the neckline as a percentage of pattern height.", "Parameters")
        self._settings["StopLossFib"] = self.Param("StopLossFib", Decimal.Zero).SetDisplay("StopLossFib", "Stop retracement from the outer pattern extreme toward the neckline.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source interval; risk exits use completed closes.", "Parameters")
        self._window = []
        self._pivots = []
        self._last_time = DateTime.MinValue
        self._previous_close = None
        self._active_stop = self._active_target = Decimal.Zero
        self._index = self._used_pivot = -1
        self._pending = None
        self.OrderRegistering += self._remember_order

    @property
    def PivotLength(self):
        return self._settings["PivotLength"].Value

    @PivotLength.setter
    def PivotLength(self, value):
        self._settings["PivotLength"].Value = value

    @property
    def PivotTolerancePercent(self):
        return self._settings["PivotTolerancePercent"].Value

    @PivotTolerancePercent.setter
    def PivotTolerancePercent(self, value):
        self._settings["PivotTolerancePercent"].Value = value

    @property
    def TargetFib(self):
        return self._settings["TargetFib"].Value

    @TargetFib.setter
    def TargetFib(self, value):
        self._settings["TargetFib"].Value = value

    @property
    def StopLossFib(self):
        return self._settings["StopLossFib"].Value

    @StopLossFib.setter
    def StopLossFib(self, value):
        self._settings["StopLossFib"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bjorgum_double_tap_strategy, self).OnReseted()
        self._window = []
        self._pivots = []
        self._last_time = DateTime.MinValue
        self._previous_close = None
        self._active_stop = self._active_target = Decimal.Zero
        self._index = self._used_pivot = -1
        self._pending = None

    def OnStarted2(self, time):
        if self.PivotLength < 1 or self.PivotTolerancePercent < 0 or self.TargetFib <= 0 or self.StopLossFib < 0 or self.StopLossFib > 100:
            raise InvalidOperationException("Positive pivot length and target, nonnegative tolerance, and a stop retracement in [0,100] are required.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise InvalidOperationException("A positive source timeframe is required.")
        super(bjorgum_double_tap_strategy, self).OnStarted2(time)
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
        before = self._previous_close
        self._previous_close = candle.ClosePrice
        self._index += 1
        self._window.append((candle.HighPrice, candle.LowPrice))
        if len(self._window) > 2 * self.PivotLength + 1:
            self._window.pop(0)
        if len(self._window) == 2 * self.PivotLength + 1:
            center = self._window[self.PivotLength]
            neighbors = [value for i, value in enumerate(self._window) if i != self.PivotLength]
            low = all(center[1] < value[1] for value in neighbors)
            high = all(center[0] > value[0] for value in neighbors)
            if low != high:
                self._add_pivot(_PivotKind.Low if low else _PivotKind.High, self._index - self.PivotLength, center[1] if low else center[0])
        if not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        if self.Position != 0:
            hit = candle.ClosePrice <= self._active_stop or candle.ClosePrice >= self._active_target if self.Position > 0 else candle.ClosePrice >= self._active_stop or candle.ClosePrice <= self._active_target
            if hit:
                self._move_to(Decimal.Zero)
            return
        if len(self._pivots) != 3 or before is None:
            return
        first, middle, last = self._pivots
        if first[0] != last[0] or first[0] == middle[0] or last[1] == self._used_pivot:
            return
        is_long = first[0] == _PivotKind.Low
        edge = min(first[2], last[2]) if is_long else max(first[2], last[2])
        height = abs(middle[2] - edge)
        if height <= 0 or abs(first[2] - last[2]) / height * Decimal(100) > self.PivotTolerancePercent:
            return
        crossed = before <= middle[2] and candle.ClosePrice > middle[2] if is_long else before >= middle[2] and candle.ClosePrice < middle[2]
        if not crossed:
            return
        sign = Decimal.One if is_long else -Decimal.One
        stop = edge + sign * height * self.StopLossFib / Decimal(100)
        target = middle[2] + sign * height * self.TargetFib / Decimal(100)
        if (target - candle.ClosePrice) * sign <= 0 or (candle.ClosePrice - stop) * sign <= 0:
            return
        self._active_stop = stop
        self._active_target = target
        self._used_pivot = last[1]
        self._move_to(sign * self.Volume)

    def _add_pivot(self, kind, index, price):
        point = (kind, index, price)
        if not self._pivots or self._pivots[-1][0] != kind:
            self._pivots.append(point)
            if len(self._pivots) > 3:
                self._pivots.pop(0)
        elif price < self._pivots[-1][2] if kind == _PivotKind.Low else price > self._pivots[-1][2]:
            self._pivots[-1] = point

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bjorgum_double_tap_strategy()
