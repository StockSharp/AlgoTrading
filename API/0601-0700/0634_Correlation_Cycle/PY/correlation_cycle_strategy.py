import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security

class correlation_cycle_strategy(Strategy):
    """Correlation Cycle Strategy"""

    def __init__(self):
        super(correlation_cycle_strategy, self).__init__()
        self._settings = {}
        self._settings["Period"] = self.Param("Period", 20).SetDisplay("Period", "Complete sine/cosine wavelength and correlation window.", "Parameters")
        self._settings["MarketStateThreshold"] = self.Param("MarketStateThreshold", Decimal.Parse("9", CultureInfo.InvariantCulture)).SetDisplay("MarketStateThreshold", "Maximum circular phase-angle change in degrees for stable state.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._prices = []
        self._angle = None

    @property
    def Period(self):
        return self._settings["Period"].Value

    @Period.setter
    def Period(self, value):
        self._settings["Period"].Value = value

    @property
    def MarketStateThreshold(self):
        return self._settings["MarketStateThreshold"].Value

    @MarketStateThreshold.setter
    def MarketStateThreshold(self, value):
        self._settings["MarketStateThreshold"].Value = value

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
        super(correlation_cycle_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._prices = []
        self._angle = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Period < 4 or self.MarketStateThreshold <= 0 or self.MarketStateThreshold > 180:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(correlation_cycle_strategy, self).OnStarted2(time)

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
        self._prices.append(candle.ClosePrice)
        if len(self._prices) > self.Period: self._prices.pop(0)
        if len(self._prices) != self.Period: return
        values = [float(v) for v in reversed(self._prices)]
        real = self._pearson(values, [Math.Cos(2 * Math.PI * i / self.Period) for i in range(self.Period)])
        imaginary = self._pearson(values, [-Math.Sin(2 * Math.PI * i / self.Period) for i in range(self.Period)])
        if real is None or imaginary is None: self._angle = None; return
        angle = Math.Atan2(-imaginary, real) * 180 / Math.PI; previous = self._angle
        if previous is not None and angle < previous and previous - angle < 270: angle = previous
        self._angle = angle
        if not self._can_trade() or previous is None: return
        stable = Math.Abs(angle - previous) < float(self.MarketStateThreshold)
        self._move_to(self.Volume if stable and angle > 0 else -self.Volume if stable and angle < 0 else Decimal(0))

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    @property
    def CorrelationAngle(self):
        return self._angle

    def _pearson(self, values, wave):
        xm = sum(values) / len(values); ym = sum(wave) / len(wave)
        xy = xx = yy = 0.0
        for x, y in zip(values, wave):
            dx, dy = x - xm, y - ym
            xy += dx * dy; xx += dx * dx; yy += dy * dy
        return max(-1.0, min(1.0, xy / Math.Sqrt(xx * yy))) if xx > 0 and yy > 0 else None

    def CreateClone(self):
        return correlation_cycle_strategy()
