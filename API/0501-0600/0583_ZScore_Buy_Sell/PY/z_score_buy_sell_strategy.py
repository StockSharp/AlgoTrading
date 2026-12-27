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


class z_score_buy_sell_strategy(Strategy):
    def __init__(self):
        super(z_score_buy_sell_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pRollingWindow = self.Param("RollingWindow", 80).SetDisplay("Rolling Window", "Rolling Window", "Strategy")
        self._pZThreshold = self.Param("ZThreshold", 2.8).SetDisplay("ZThreshold", "ZThreshold", "Strategy")
        self._pCoolDown = self.Param("CoolDown", 5).SetDisplay("Cool Down", "Cool Down", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def RollingWindow(self):
        return int(self._pRollingWindow.Value)

    @RollingWindow.setter
    def RollingWindow(self, value):
        self._pRollingWindow.Value = value

    @property
    def ZThreshold(self):
        return float(self._pZThreshold.Value)

    @ZThreshold.setter
    def ZThreshold(self, value):
        self._pZThreshold.Value = value

    @property
    def CoolDown(self):
        return int(self._pCoolDown.Value)

    @CoolDown.setter
    def CoolDown(self, value):
        self._pCoolDown.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._bar_index = -1
        self._last_buy = -1000000000
        self._last_sell = -1000000000

    def OnReseted(self):
        super(z_score_buy_sell_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(z_score_buy_sell_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.RollingWindow
        self._deviation = StandardDeviation()
        self._deviation.Length = self.RollingWindow
        if self.CoolDown < 0 or self.ZThreshold <= 0:
            raise InvalidOperationException("A nonnegative cooldown and positive threshold are required.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        if not self._mean.IsFormed:
            return
        z = 0.0 if deviation == 0 else (float(candle.ClosePrice) - mean) / deviation
        is_buy = z < -self.ZThreshold and self._bar_index - self._last_buy >= self.CoolDown
        is_sell = z > self.ZThreshold and self._bar_index - self._last_sell >= self.CoolDown
        if not self._can_trade:
            return
        if is_buy and self.Position <= 0:
            self._apply_target(self.Volume)
            self._last_buy = self._bar_index
        elif is_sell and self.Position >= 0:
            self._apply_target(Decimal.Negate(self.Volume))
            self._last_sell = self._bar_index

    def CreateClone(self):
        return z_score_buy_sell_strategy()
