import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class berlin_candles_strategy(Strategy):
    def __init__(self):
        super(berlin_candles_strategy, self).__init__()
        self._pSmoothing = self.Param("Smoothing", 1).SetDisplay("Smoothing", "Smoothing", "Strategy")
        self._pBaselinePeriod = self.Param("BaselinePeriod", 26).SetDisplay("Baseline Period", "Baseline Period", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def Smoothing(self):
        return int(self._pSmoothing.Value)

    @Smoothing.setter
    def Smoothing(self, value):
        self._pSmoothing.Value = value

    @property
    def BaselinePeriod(self):
        return int(self._pBaselinePeriod.Value)

    @BaselinePeriod.setter
    def BaselinePeriod(self, value):
        self._pBaselinePeriod.Value = value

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
        self._range = []
        self._ha_open = None
        self._ha_close = None

    def OnReseted(self):
        super(berlin_candles_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(berlin_candles_strategy, self).OnStarted2(time)
        self._reset_state()
        self._open = ExponentialMovingAverage()
        self._open.Length = self.Smoothing
        self._close = ExponentialMovingAverage()
        self._close.Length = self.Smoothing
        if self.BaselinePeriod < 1:
            raise InvalidOperationException("A positive baseline period is required.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._open)
            self._plot(area, self._close)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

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

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        ha_open = (float(candle.OpenPrice) + float(candle.ClosePrice)) / 2.0 if self._ha_open is None else (self._ha_open + self._ha_close) / 2.0
        ha_close = float(candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 4.0
        self._ha_open, self._ha_close = ha_open, ha_close
        open_value = self._number_value(self._open, ha_open, candle.OpenTime)
        close = self._number_value(self._close, ha_close, candle.OpenTime)
        self._range.append((float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._range) > self.BaselinePeriod:
            self._range.pop(0)
        if len(self._range) < self.BaselinePeriod or not self._open.IsFormed:
            return
        middle = (max(value[0] for value in self._range) + min(value[1] for value in self._range)) / 2.0
        is_buy = close > open_value and close > middle
        is_sell = close < open_value and close < middle
        if not self._can_trade:
            return
        if is_buy and self.Position <= 0:
            self._apply_target(self.Volume)
        elif is_sell and self.Position >= 0:
            self._apply_target(Decimal.Negate(self.Volume))

    def CreateClone(self):
        return berlin_candles_strategy()
