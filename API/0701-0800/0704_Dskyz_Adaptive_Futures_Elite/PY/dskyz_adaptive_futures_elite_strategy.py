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
from StockSharp.Algo.Indicators import KaufmanAdaptiveMovingAverage, ExponentialMovingAverage, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class dskyz_adaptive_futures_elite_strategy(Strategy):
    """Dskyz Adaptive Futures Elite trading rules."""

    def __init__(self):
        super(dskyz_adaptive_futures_elite_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastLength"] = self.Param("FastLength", 10).SetDisplay("FastLength", "FastLength calculation length.", "Parameters")
        self._settings["SlowLength"] = self.Param("SlowLength", 30).SetDisplay("SlowLength", "SlowLength calculation length.", "Parameters")
        self._settings["FastSmoothing"] = self.Param("FastSmoothing", 2).SetDisplay("FastSmoothing", "FastSmoothing calculation length.", "Parameters")
        self._settings["SlowSmoothing"] = self.Param("SlowSmoothing", 30).SetDisplay("SlowSmoothing", "SlowSmoothing calculation length.", "Parameters")
        self._settings["IsRsiFilterEnabled"] = self.Param("IsRsiFilterEnabled", True).SetDisplay("IsRsiFilterEnabled", "IsRsiFilterEnabled switch.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._settings["RsiThreshold"] = self.Param("RsiThreshold", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("RsiThreshold", "RsiThreshold threshold.", "Parameters")
        self._settings["IsTrendFilterEnabled"] = self.Param("IsTrendFilterEnabled", True).SetDisplay("IsTrendFilterEnabled", "IsTrendFilterEnabled switch.", "Parameters")
        self._settings["TrendLength"] = self.Param("TrendLength", 100).SetDisplay("TrendLength", "TrendLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = None
        self._price_area = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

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
    def FastSmoothing(self):
        return self._settings["FastSmoothing"].Value

    @FastSmoothing.setter
    def FastSmoothing(self, value):
        self._settings["FastSmoothing"].Value = value

    @property
    def SlowSmoothing(self):
        return self._settings["SlowSmoothing"].Value

    @SlowSmoothing.setter
    def SlowSmoothing(self, value):
        self._settings["SlowSmoothing"].Value = value

    @property
    def IsRsiFilterEnabled(self):
        return self._settings["IsRsiFilterEnabled"].Value

    @IsRsiFilterEnabled.setter
    def IsRsiFilterEnabled(self, value):
        self._settings["IsRsiFilterEnabled"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def RsiThreshold(self):
        return self._settings["RsiThreshold"].Value

    @RsiThreshold.setter
    def RsiThreshold(self, value):
        self._settings["RsiThreshold"].Value = value

    @property
    def IsTrendFilterEnabled(self):
        return self._settings["IsTrendFilterEnabled"].Value

    @IsTrendFilterEnabled.setter
    def IsTrendFilterEnabled(self, value):
        self._settings["IsTrendFilterEnabled"].Value = value

    @property
    def TrendLength(self):
        return self._settings["TrendLength"].Value

    @TrendLength.setter
    def TrendLength(self, value):
        self._settings["TrendLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dskyz_adaptive_futures_elite_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = None
        self._price_area = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastLength, self.SlowLength, self.FastSmoothing, self.RsiLength, self.TrendLength) < 1 or self.SlowSmoothing <= self.FastSmoothing or not 0 <= self.RsiThreshold < 100:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dskyz_adaptive_futures_elite_strategy, self).OnStarted2(time)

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
        fast = self._adaptive("fast", self.FastLength, candle); slow = self._adaptive("slow", self.SlowLength, candle); rsi = self._rsi("rsi", self.RsiLength, candle.ClosePrice, candle.OpenTime); trend = self._ema("trend", self.TrendLength, candle.ClosePrice, candle.OpenTime)
        if fast is None or slow is None: return
        difference = fast - slow; previous = self._previous_difference; self._previous_difference = difference
        if not self._can_trade() or previous is None or self.IsRsiFilterEnabled and rsi is None or self.IsTrendFilterEnabled and trend is None: return
        if previous <= 0 and difference > 0 and (not self.IsRsiFilterEnabled or rsi > self.RsiThreshold) and (not self.IsTrendFilterEnabled or candle.ClosePrice > trend) and self.Position <= 0: self._move_to(self.Volume)
        elif previous >= 0 and difference < 0 and (not self.IsRsiFilterEnabled or rsi < Decimal(100) - self.RsiThreshold) and (not self.IsTrendFilterEnabled or candle.ClosePrice < trend) and self.Position >= 0: self._move_to(-self.Volume)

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
    def _adaptive(self, key, length, candle):
        if key not in self._indicators:
            indicator = KaufmanAdaptiveMovingAverage(); indicator.Length = length; indicator.FastSCPeriod = self.FastSmoothing; indicator.SlowSCPeriod = self.SlowSmoothing; self._indicators[key] = indicator
        return self._read(self._indicators[key], candle.ClosePrice, candle.OpenTime)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key == "trend":
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

    def CreateClone(self):
        return dskyz_adaptive_futures_elite_strategy()
