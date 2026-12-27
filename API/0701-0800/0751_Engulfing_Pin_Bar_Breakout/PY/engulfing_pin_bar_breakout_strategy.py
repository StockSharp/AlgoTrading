import clr

clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, ValueTuple, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Level1Fields
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Algo.Indicators import IndicatorHelper
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class engulfing_pin_bar_breakout_strategy(Strategy):
    def __init__(self):
        super(engulfing_pin_bar_breakout_strategy, self).__init__()
        self._pLongProfitRatio = self.Param("LongProfitRatio", 5.0).SetDisplay("Long Profit Ratio", "Long Profit Ratio", "Strategy")
        self._pShortProfitRatio = self.Param("ShortProfitRatio", 4.0).SetDisplay("Short Profit Ratio", "Short Profit Ratio", "Strategy")
        self._pRiskPercent = self.Param("RiskPercent", 0.02).SetDisplay("Risk Percent", "Risk Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OwnTradeReceived += self._on_fill

    @property
    def LongProfitRatio(self):
        return float(self._pLongProfitRatio.Value)

    @LongProfitRatio.setter
    def LongProfitRatio(self, value):
        self._pLongProfitRatio.Value = value

    @property
    def ShortProfitRatio(self):
        return float(self._pShortProfitRatio.Value)

    @ShortProfitRatio.setter
    def ShortProfitRatio(self, value):
        self._pShortProfitRatio.Value = value

    @property
    def RiskPercent(self):
        return float(self._pRiskPercent.Value)

    @RiskPercent.setter
    def RiskPercent(self, value):
        self._pRiskPercent.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._bars = []
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._capacity = 0
        self._entry_price = 0.0
        self._filled_position = 0.0
        self._signal_stop = 0.0
        self._take_price = 0.0

    def OnReseted(self):
        super(engulfing_pin_bar_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        if self.RiskPercent <= 0 or self.RiskPercent > 1:
            raise InvalidOperationException("RiskPercent must be a fraction in (0, 1].")
        super(engulfing_pin_bar_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = 8

        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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

    def _on_fill(self, strategy, trade):
        position = self.Position
        if position == 0:
            self._entry_price = Decimal.Zero
        elif self._filled_position == 0 or (position > 0) != (self._filled_position > 0):
            self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(position) > Math.Abs(self._filled_position):
            previous = Decimal.Multiply(self._entry_price, Math.Abs(self._filled_position))
            current = Decimal.Multiply(trade.Trade.TradePrice, trade.Trade.TradeVolume)
            self._entry_price = Decimal.Divide(Decimal.Add(previous, current), Math.Abs(position))
        self._filled_position = position
        if position != 0:
            distance = Math.Abs(Decimal.Subtract(self._entry_price, self._signal_stop))
            ratio = Decimal(self.LongProfitRatio if position > 0 else self.ShortProfitRatio)
            move = Decimal.Multiply(distance, ratio)
            self._take_price = Decimal.Add(self._entry_price, move if position > 0 else Decimal.Negate(move))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bars.append(candle)
        if len(self._bars) > self._capacity:
            self._bars.pop(0)
        if len(self._bars) < 3 or not self._can_trade:
            return
        price = candle.ClosePrice
        if self.Position != 0:
            if (price <= self._signal_stop or price >= self._take_price) if self.Position > 0 else (price >= self._signal_stop or price <= self._take_price):
                self._apply_target(0)
            return
        signal, previous = self._bars[-2], self._bars[-3]
        opening, closing = signal.OpenPrice, signal.ClosePrice
        body = Math.Abs(Decimal.Subtract(closing, opening))
        upper = Decimal.Subtract(signal.HighPrice, max(opening, closing))
        lower = Decimal.Subtract(min(opening, closing), signal.LowPrice)
        bullish = body > 0 and lower >= Decimal.Multiply(Decimal(2), body) and upper <= body or closing > opening and previous.ClosePrice < previous.OpenPrice and opening <= previous.ClosePrice and closing >= previous.OpenPrice
        bearish = body > 0 and upper >= Decimal.Multiply(Decimal(2), body) and lower <= body or closing < opening and previous.ClosePrice > previous.OpenPrice and opening >= previous.ClosePrice and closing <= previous.OpenPrice
        side = 1 if bullish and price > signal.HighPrice else -1 if bearish and price < signal.LowPrice else 0
        if side == 0:
            return
        stop = signal.LowPrice if side > 0 else signal.HighPrice
        self._signal_stop = stop
        risk = Math.Abs(Decimal.Subtract(candle.ClosePrice, stop))
        if risk <= 0:
            return
        if self.Portfolio.CurrentValue is None:
            raise InvalidOperationException("Current portfolio value is required for risk sizing.")
        budget = Decimal.Multiply(self.Portfolio.CurrentValue, Decimal(self.RiskPercent))
        quantity = min(self.Volume, Decimal.Divide(budget, risk))
        step = self.Security.VolumeStep
        if step is not None and step > 0:
            quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(quantity, step)), step)
        if quantity > 0:
            self._apply_target(quantity if side > 0 else Decimal.Negate(quantity))

    def CreateClone(self):
        return engulfing_pin_bar_breakout_strategy()
