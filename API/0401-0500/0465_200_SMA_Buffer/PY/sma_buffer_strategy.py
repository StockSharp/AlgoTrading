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


class sma_buffer_strategy(Strategy):
    def __init__(self):
        super(sma_buffer_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSmaLength = self.Param("SmaLength", 200).SetDisplay("Sma Length", "Sma Length", "Strategy")
        self._pEntryPercent = self.Param("EntryPercent", 5.0).SetDisplay("Entry Percent", "Entry Percent", "Strategy")
        self._pExitPercent = self.Param("ExitPercent", 3.0).SetDisplay("Exit Percent", "Exit Percent", "Strategy")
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
    def SmaLength(self):
        return int(self._pSmaLength.Value)

    @SmaLength.setter
    def SmaLength(self, value):
        self._pSmaLength.Value = value

    @property
    def EntryPercent(self):
        return float(self._pEntryPercent.Value)

    @EntryPercent.setter
    def EntryPercent(self, value):
        self._pEntryPercent.Value = value

    @property
    def ExitPercent(self):
        return float(self._pExitPercent.Value)

    @ExitPercent.setter
    def ExitPercent(self, value):
        self._pExitPercent.Value = value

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
        super(sma_buffer_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(sma_buffer_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.SmaLength < 1 or self.CooldownBars < 0:
            raise InvalidOperationException("Positive lengths and a nonnegative cooldown are required.")
        self._indicator = SimpleMovingAverage()
        self._indicator.Length = self.SmaLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._indicator)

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
        if self.Position > 0 and (float(candle.ClosePrice) < value * (1.0 - self.ExitPercent / 100.0)):
            self._apply_target(Decimal.Zero)
            self._cooldown = self.CooldownBars
        elif self.Position == 0 and can_enter and (float(candle.ClosePrice) > value * (1.0 + self.EntryPercent / 100.0)):
            self._apply_target(self.Volume)
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return sma_buffer_strategy()
