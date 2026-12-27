import clr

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

class covid_statistics_tracker_strategy(Strategy):
    """Covid Statistics Tracker Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(covid_statistics_tracker_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Region"] = self.Param("Region", "US").SetDisplay("Region", "Region selection.", "Parameters")
        self._settings["Lookback"] = self.Param("Lookback", 2).SetDisplay("Lookback", "Lookback calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._cases = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def Region(self):
        return self._settings["Region"].Value

    @Region.setter
    def Region(self, value):
        self._settings["Region"].Value = value

    @property
    def Lookback(self):
        return self._settings["Lookback"].Value

    @Lookback.setter
    def Lookback(self, value):
        self._settings["Lookback"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(covid_statistics_tracker_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._cases = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or not self.Region or not self.Region.strip() or self.Lookback < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(covid_statistics_tracker_strategy, self).OnStarted2(time)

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
        growth = self.GetGrowth(candle.OpenTime)
        if growth is None or not self._can_trade(): return
        if growth < 1: self._move_to(self.Volume)
        elif growth > 1: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def PublishCases(self, region, published, cases):
        if not region or not region.strip() or published.Kind != DateTimeKind.Utc or cases < 0: raise InvalidOperationException("A region, UTC publication timestamp and nonnegative cumulative case count are required.")
        values = self._cases.setdefault(region.upper(), [])
        if values and (published <= values[-1][0] or cases < values[-1][1]): raise InvalidOperationException("Case publications must be chronological and cumulative.")
        values.append((published, cases))

    def GetGrowth(self, time):
        if self.Lookback < 1: return None
        visible = [v for v in self._cases.get(self.Region.upper(), []) if v[0] <= time][-(2 * self.Lookback + 1):]
        if len(visible) < 2 * self.Lookback + 1: return None
        previous = visible[self.Lookback][1] - visible[0][1]
        return (visible[-1][1] - visible[self.Lookback][1]) / previous if previous > 0 else None

    def CreateClone(self):
        return covid_statistics_tracker_strategy()
