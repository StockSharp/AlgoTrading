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


class rsi_30_70_strategy(Strategy):
    def __init__(self):
        super(rsi_30_70_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pRsiOverbought = self.Param("RsiOverbought", 70).SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy")
        self._pRsiOversold = self.Param("RsiOversold", 30).SetDisplay("Rsi Oversold", "Rsi Oversold", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def RsiOverbought(self):
        return int(self._pRsiOverbought.Value)

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._pRsiOverbought.Value = value

    @property
    def RsiOversold(self):
        return int(self._pRsiOversold.Value)

    @RsiOversold.setter
    def RsiOversold(self, value):
        self._pRsiOversold.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._indicator = None
        self._cooldown = 0

    def OnReseted(self):
        super(rsi_30_70_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(rsi_30_70_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.RsiLength < 1 or self.CooldownBars < 0:
            raise InvalidOperationException("Positive lengths and a nonnegative cooldown are required.")
        self._indicator = RelativeStrengthIndex()
        self._indicator.Length = self.RsiLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._indicator)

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
        value = self._candle_value(self._indicator, candle)
        if not self._indicator.IsFormed:
            return
        can_enter = self._cooldown == 0
        if self._cooldown > 0:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position > 0 and (value > self.RsiOverbought):
            self._apply_target(Decimal.Zero)
            self._cooldown = self.CooldownBars
        elif self.Position == 0 and can_enter and (value < self.RsiOversold):
            self._apply_target(self.Volume)
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return rsi_30_70_strategy()
