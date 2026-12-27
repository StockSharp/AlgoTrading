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

class dual_phase_trend_regime_strategy(Strategy):
    """Dual Phase Trend Regime trading rules."""

    def __init__(self):
        super(dual_phase_trend_regime_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["VolatilityPeriod"] = self.Param("VolatilityPeriod", 20).SetDisplay("VolatilityPeriod", "VolatilityPeriod calculation length.", "Parameters")
        self._settings["CurrentPeriod"] = self.Param("CurrentPeriod", 50).SetDisplay("CurrentPeriod", "CurrentPeriod calculation length.", "Parameters")
        self._settings["RefitInterval"] = self.Param("RefitInterval", 10).SetDisplay("RefitInterval", "RefitInterval calculation length.", "Parameters")
        self._settings["Smoothing"] = self.Param("Smoothing", 5).SetDisplay("Smoothing", "Smoothing calculation length.", "Parameters")
        self._settings["FastLength"] = self.Param("FastLength", 10).SetDisplay("FastLength", "FastLength calculation length.", "Parameters")
        self._settings["SlowLength"] = self.Param("SlowLength", 30).SetDisplay("SlowLength", "SlowLength calculation length.", "Parameters")
        self._settings["SignalSource"] = self.Param("SignalSource", "Both").SetDisplay("SignalSource", "SignalSource selection.", "Parameters")
        self._settings["TradeDirection"] = self.Param("TradeDirection", "Both").SetDisplay("TradeDirection", "TradeDirection selection.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_close = self._previous_difference = self._threshold = self._high_regime = None; self._refit = 0
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def VolatilityPeriod(self):
        return self._settings["VolatilityPeriod"].Value

    @VolatilityPeriod.setter
    def VolatilityPeriod(self, value):
        self._settings["VolatilityPeriod"].Value = value

    @property
    def CurrentPeriod(self):
        return self._settings["CurrentPeriod"].Value

    @CurrentPeriod.setter
    def CurrentPeriod(self, value):
        self._settings["CurrentPeriod"].Value = value

    @property
    def RefitInterval(self):
        return self._settings["RefitInterval"].Value

    @RefitInterval.setter
    def RefitInterval(self, value):
        self._settings["RefitInterval"].Value = value

    @property
    def Smoothing(self):
        return self._settings["Smoothing"].Value

    @Smoothing.setter
    def Smoothing(self, value):
        self._settings["Smoothing"].Value = value

    @property
    def FastLength(self):
        return self._settings["FastLength"].Value

    @FastLength.setter
    def FastLength(self, value):
        self._settings["FastLength"].Value = value

    @property
    def SlowLength(self):
        return self._settings["SlowLength"].Value

    @SlowLength.setter
    def SlowLength(self, value):
        self._settings["SlowLength"].Value = value

    @property
    def SignalSource(self):
        return self._settings["SignalSource"].Value

    @SignalSource.setter
    def SignalSource(self, value):
        self._settings["SignalSource"].Value = value

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dual_phase_trend_regime_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_close = self._previous_difference = self._threshold = self._high_regime = None; self._refit = 0
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.VolatilityPeriod, self.CurrentPeriod, self.FastLength, self.SlowLength) < 2 or min(self.RefitInterval, self.Smoothing) < 1 or self.SignalSource not in ("Both", "Regime", "Oscillator") or self.TradeDirection not in ("Both", "Long", "Short"):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dual_phase_trend_regime_strategy, self).OnStarted2(time)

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
        fast_prices = self._window("fast", candle.ClosePrice, self.FastLength); slow_prices = self._window("slow", candle.ClosePrice, self.SlowLength); old_close = self._previous_close; self._previous_close = candle.ClosePrice
        if old_close is None or old_close <= 0: return
        returns = self._window("returns", candle.ClosePrice / old_close - Decimal(1), self.VolatilityPeriod)
        if len(returns) < self.VolatilityPeriod: return
        volatility = self._mean("smooth", self.Smoothing, self._sd(returns))
        if volatility is None: return
        history = self._window("fit", volatility, self.CurrentPeriod)
        if len(history) < self.CurrentPeriod or len(fast_prices) < self.FastLength or len(slow_prices) < self.SlowLength: return
        self._refit += 1
        if self._threshold is None or self._refit > self.RefitInterval: self._threshold = sum(history, Decimal(0)) / Decimal(len(history)); self._refit = 0
        high = volatility > self._threshold; fast = self._slope(fast_prices); slow = self._slope(slow_prices); difference = fast - slow
        regime_signal = Math.Sign(fast if high else slow) if self._high_regime is not None and high != self._high_regime else 0
        cross_signal = 1 if self._previous_difference is not None and self._previous_difference <= 0 and difference > 0 else -1 if self._previous_difference is not None and self._previous_difference >= 0 and difference < 0 else 0
        self._high_regime = high; self._previous_difference = difference
        direction = regime_signal if self.SignalSource == "Regime" else cross_signal if self.SignalSource == "Oscillator" else regime_signal if regime_signal != 0 else cross_signal
        if not self._can_trade(): return
        if direction > 0 and self.TradeDirection != "Short" and self.Position <= 0: self._move_to(self.Volume)
        elif direction < 0 and self.TradeDirection != "Long" and self.Position >= 0: self._move_to(-self.Volume)
        elif self.Position != 0 and direction * self.Position < 0: self._move_to(Decimal(0))

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    @staticmethod
    def _sd(values):
        mean = sum(values, Decimal(0)) / Decimal(len(values))
        return Convert.ToDecimal(Math.Sqrt(float(sum(((v - mean) * (v - mean) for v in values), Decimal(0)) / Decimal(len(values)))))

    @staticmethod
    def _slope(values):
        n = len(values); center = Decimal(n - 1) / Decimal(2); mean = sum(values, Decimal(0)) / Decimal(n)
        return sum(((Decimal(i) - center) * (v - mean) for i, v in enumerate(values)), Decimal(0)) / (Decimal(n) * Decimal(n * n - 1) / Decimal(12))

    def CreateClone(self):
        return dual_phase_trend_regime_strategy()
