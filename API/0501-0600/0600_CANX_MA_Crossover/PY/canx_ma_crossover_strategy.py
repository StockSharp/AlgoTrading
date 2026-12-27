import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class canx_ma_crossover_strategy(Strategy):
    """CANX MA Crossover Strategy"""

    def __init__(self):
        super(canx_ma_crossover_strategy, self).__init__()
        self._settings = {}
        self._settings["FastEmaPeriod"] = self.Param("FastEmaPeriod", 12).SetDisplay("FastEmaPeriod", "Fast HL2 EMA.", "Parameters")
        self._settings["Multiplier"] = self.Param("Multiplier", 3).SetDisplay("Multiplier", "Slow EMA length is fast length times this integer.", "Parameters")
        self._settings["IsLongOnly"] = self.Param("IsLongOnly", True).SetDisplay("IsLongOnly", "Close longs on a bearish crossing without opening shorts.", "Parameters")
        self._settings["StartYear"] = self.Param("StartYear", 2000).SetDisplay("StartYear", "First UTC year allowing new exposure.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._fast = self._slow = None
        self._previous_fast = self._previous_slow = None

    @property
    def FastEmaPeriod(self):
        return self._settings["FastEmaPeriod"].Value

    @FastEmaPeriod.setter
    def FastEmaPeriod(self, value):
        self._settings["FastEmaPeriod"].Value = value

    @property
    def Multiplier(self):
        return self._settings["Multiplier"].Value

    @Multiplier.setter
    def Multiplier(self, value):
        self._settings["Multiplier"].Value = value

    @property
    def IsLongOnly(self):
        return self._settings["IsLongOnly"].Value

    @IsLongOnly.setter
    def IsLongOnly(self, value):
        self._settings["IsLongOnly"].Value = value

    @property
    def StartYear(self):
        return self._settings["StartYear"].Value

    @StartYear.setter
    def StartYear(self, value):
        self._settings["StartYear"].Value = value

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
        super(canx_ma_crossover_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._fast = self._slow = None
        self._previous_fast = self._previous_slow = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.FastEmaPeriod < 1 or self.Multiplier < 2 or self.FastEmaPeriod * self.Multiplier > 2147483647 or self.StartYear < 1 or self.StartYear > 9999:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._fast = ExponentialMovingAverage(); self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage(); self._slow.Length = self.FastEmaPeriod * self.Multiplier
        super(canx_ma_crossover_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        median = (candle.HighPrice + candle.LowPrice) / Decimal(2)
        fast = self._read(self._fast, median, candle.OpenTime); slow = self._read(self._slow, median, candle.OpenTime)
        pf, pl = self._previous_fast, self._previous_slow; self._previous_fast, self._previous_slow = fast, slow
        if not self._can_trade() or candle.OpenTime.Year < self.StartYear or fast is None or slow is None or pf is None or pl is None: return
        if pf <= pl and fast > slow: self._move_to(self.Volume)
        elif pf >= pl and fast < slow: self._move_to(Decimal(0) if self.IsLongOnly else -self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return canx_ma_crossover_strategy()
