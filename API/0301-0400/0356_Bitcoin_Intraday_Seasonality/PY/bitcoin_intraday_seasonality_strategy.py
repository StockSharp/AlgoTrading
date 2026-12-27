import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, Int32, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class bitcoin_intraday_seasonality_strategy(Strategy):
    def __init__(self):
        super(bitcoin_intraday_seasonality_strategy, self).__init__()
        self._pHoursLong = self.Param("HoursLong", Array[Int32]([0,1,2,3])).SetDisplay("Hours Long", "Hours Long", "Strategy")
        self._pMinTradeUsd = self.Param("MinTradeUsd", 200.0).SetDisplay("Min Trade Usd", "Min Trade Usd", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def HoursLong(self):
        return self._pHoursLong.Value

    @HoursLong.setter
    def HoursLong(self, value):
        self._pHoursLong.Value = value

    @property
    def MinTradeUsd(self):
        return float(self._pMinTradeUsd.Value)

    @MinTradeUsd.setter
    def MinTradeUsd(self, value):
        self._pMinTradeUsd.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None


    def OnReseted(self):
        super(bitcoin_intraday_seasonality_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bitcoin_intraday_seasonality_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.HoursLong is None or len(self.HoursLong) == 0 or any(h < 0 or h > 23 for h in self.HoursLong) or self.Security.VolumeStep is None or self.Security.VolumeStep <= 0 or self.Security.MinVolume is None or self.Security.MinVolume <= 0:
            raise InvalidOperationException("HoursLong must contain UTC hours 0..23 and volume metadata must be positive.")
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

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        if not self._can_trade or candle.ClosePrice <= 0:
            return
        hour = candle.CloseTime.AddTicks(1).Hour
        equity = max(self.Portfolio.CurrentValue or Decimal(0),Decimal(0))
        step = self.Security.VolumeStep
        target = Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Divide(equity,candle.ClosePrice),step)),step) if hour in self.HoursLong else Decimal(0)
        difference = Decimal.Subtract(target,self.Position)
        if target != 0 and (Decimal.Multiply(Decimal.Abs(difference),candle.ClosePrice) < Decimal(self.MinTradeUsd) or Decimal.Abs(difference) < self.Security.MinVolume):
            return
        self._apply_target(target)

    def CreateClone(self):
        return bitcoin_intraday_seasonality_strategy()
