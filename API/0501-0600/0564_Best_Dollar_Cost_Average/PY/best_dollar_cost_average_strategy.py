import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class best_dollar_cost_average_strategy(Strategy):
    def __init__(self):
        super(best_dollar_cost_average_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pAmountPerPeriod = self.Param("AmountPerPeriod", 100.0).SetDisplay("Amount Per Period", "Amount Per Period", "Strategy")
        self._pInterval = self.Param("Interval", "Weekly").SetDisplay("Interval", "Interval", "Strategy")
        self._pStartDate = self.Param("StartDate", DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("Start Date", "Start Date", "Strategy")
        self._pEndDate = self.Param("EndDate", DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("End Date", "End Date", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def AmountPerPeriod(self):
        return float(self._pAmountPerPeriod.Value)

    @AmountPerPeriod.setter
    def AmountPerPeriod(self, value):
        self._pAmountPerPeriod.Value = value

    @property
    def Interval(self):
        return self._pInterval.Value

    @Interval.setter
    def Interval(self, value):
        self._pInterval.Value = value

    @property
    def StartDate(self):
        return self._pStartDate.Value

    @StartDate.setter
    def StartDate(self, value):
        self._pStartDate.Value = value

    @property
    def EndDate(self):
        return self._pEndDate.Value

    @EndDate.setter
    def EndDate(self, value):
        self._pEndDate.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._previous_period = None

    def OnReseted(self):
        super(best_dollar_cost_average_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(best_dollar_cost_average_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.AmountPerPeriod <= 0 or self.StartDate.Kind != DateTimeKind.Utc or self.EndDate.Kind != DateTimeKind.Utc or self.StartDate > self.EndDate or self.Interval not in ('Daily', 'Weekly', 'Monthly'):
            raise InvalidOperationException("A positive budget, UTC date range, and Daily, Weekly, or Monthly interval are required.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

    def _record_pending(self, order):
        self._pending_order = order

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _apply_target(self, target):
        if not isinstance(target, Decimal):
            target = Decimal(target)
        delta = Decimal.Subtract(target, self.Position)
        if delta > 0:
            self._pending_order = self.BuyMarket(delta)
        elif delta < 0:
            self._pending_order = self.SellMarket(Decimal.Negate(delta))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        if not self._can_trade or candle.ClosePrice <= 0:
            return
        date = candle.OpenTime.Date
        if date < self.StartDate.Date or date > self.EndDate.Date:
            return
        if self.Interval == "Daily":
            period = date
        elif self.Interval == "Weekly":
            period = date.AddDays(-((int(date.DayOfWeek) + 6) % 7))
        else:
            period = DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc)
        if period == self._previous_period:
            return
        step = self.Security.VolumeStep if self.Security.VolumeStep is not None else Decimal.One
        budget = Decimal.Parse(str(self.AmountPerPeriod), __import__('System').Globalization.CultureInfo.InvariantCulture)
        quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Divide(budget, candle.ClosePrice), step)), step)
        if self.Security.MaxVolume is not None:
            maximum = Decimal.Multiply(Decimal.Floor(Decimal.Divide(self.Security.MaxVolume, step)), step)
            if quantity > maximum:
                quantity = maximum
        minimum = self.Security.MinVolume if self.Security.MinVolume is not None else step
        if quantity < minimum:
            return
        self._apply_target(Decimal.Add(self.Position, quantity))
        self._previous_period = period

    def CreateClone(self):
        return best_dollar_cost_average_strategy()
