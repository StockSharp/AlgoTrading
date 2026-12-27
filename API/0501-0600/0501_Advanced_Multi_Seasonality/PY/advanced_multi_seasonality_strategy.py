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


class advanced_multi_seasonality_strategy(Strategy):
    def __init__(self):
        super(advanced_multi_seasonality_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pPeriods = self.Param("Periods", Array[String]([])).SetDisplay("Periods", "Periods", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def Periods(self):
        return self._pPeriods.Value

    @Periods.setter
    def Periods(self, value):
        self._pPeriods.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._periods = []

    def OnReseted(self):
        super(advanced_multi_seasonality_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(advanced_multi_seasonality_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.Periods is None or not 1 <= len(self.Periods) <= 4:
            raise InvalidOperationException("Configure between one and four seasonal periods as MM-dd|holdingDays|Buy/Sell.")
        for value in self.Periods:
            parts = value.split('|')
            try:
                month, day = [int(part) for part in parts[0].split('-')]
                DateTime(2000, month, day)
                days = int(parts[1])
                if len(parts) != 3 or not 1 <= days <= 366 or parts[2] not in ("Buy", "Sell"):
                    raise ValueError()
                self._periods.append((month, day, days, parts[2]))
            except (ValueError, IndexError):
                raise InvalidOperationException("A seasonal period must be MM-dd|holdingDays|Buy/Sell with one to 366 holding days.")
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
        if not self._can_trade:
            return
        date = candle.OpenTime.Date
        target = Decimal.Zero
        for month, day, days, side in self._periods:
            active = False
            for year in (date.Year - 1, date.Year):
                if year < 1 or day > DateTime.DaysInMonth(year, month):
                    continue
                start = DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc)
                active = active or start <= date < start.AddDays(days)
            if active:
                target = self.Volume if side == "Buy" else Decimal.Negate(self.Volume)
                break
        if target != self.Position:
            self._apply_target(target)

    def CreateClone(self):
        return advanced_multi_seasonality_strategy()
