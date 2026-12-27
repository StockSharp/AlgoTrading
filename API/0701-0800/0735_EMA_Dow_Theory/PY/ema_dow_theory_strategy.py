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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ema_dow_theory_strategy(Strategy):
    """EMA Dow Theory trading rules."""

    def __init__(self):
        super(ema_dow_theory_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 47).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 50).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._settings["SwingLength"] = self.Param("SwingLength", 6).SetDisplay("SwingLength", "SwingLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._bars = []; self._swing_high = self._swing_low = None
        self._price_area = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def SlowEmaLength(self):
        return self._settings["SlowEmaLength"].Value

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._settings["SlowEmaLength"].Value = value

    @property
    def SwingLength(self):
        return self._settings["SwingLength"].Value

    @SwingLength.setter
    def SwingLength(self, value):
        self._settings["SwingLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_dow_theory_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._bars = []; self._swing_high = self._swing_low = None
        self._price_area = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.SlowEmaLength, self.SwingLength) < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_dow_theory_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self._price_area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime)
        self._bars.append(candle)
        if len(self._bars) > 2 * self.SwingLength + 1: self._bars.pop(0)
        if len(self._bars) == 2 * self.SwingLength + 1:
            pivot = self._bars[self.SwingLength]
            if all(b.HighPrice < pivot.HighPrice for i, b in enumerate(self._bars) if i != self.SwingLength): self._swing_high = pivot.HighPrice
            if all(b.LowPrice > pivot.LowPrice for i, b in enumerate(self._bars) if i != self.SwingLength): self._swing_low = pivot.LowPrice
        if not self._can_trade() or fast is None or slow is None: return
        if fast >= slow and self._swing_high is not None and candle.ClosePrice > self._swing_high and self.Position <= 0: self._move_to(self.Volume)
        elif fast < slow and self._swing_low is not None and candle.ClosePrice < self._swing_low and self.Position >= 0: self._move_to(-self.Volume)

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
            if self._price_area is not None and key in ("fast", "slow"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def CreateClone(self):
        return ema_dow_theory_strategy()
