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


class bollinger_aroon_strategy(Strategy):
    def __init__(self):
        super(bollinger_aroon_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBBLength = self.Param("BBLength", 20).SetDisplay("BBLength", "BBLength", "Strategy")
        self._pBBMultiplier = self.Param("BBMultiplier", 2.0).SetDisplay("BBMultiplier", "BBMultiplier", "Strategy")
        self._pAroonLength = self.Param("AroonLength", 288).SetDisplay("Aroon Length", "Aroon Length", "Strategy")
        self._pAroonConfirmation = self.Param("AroonConfirmation", 90.0).SetDisplay("Aroon Confirmation", "Aroon Confirmation", "Strategy")
        self._pAroonStop = self.Param("AroonStop", 70.0).SetDisplay("Aroon Stop", "Aroon Stop", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BBLength(self):
        return int(self._pBBLength.Value)

    @BBLength.setter
    def BBLength(self, value):
        self._pBBLength.Value = value

    @property
    def BBMultiplier(self):
        return float(self._pBBMultiplier.Value)

    @BBMultiplier.setter
    def BBMultiplier(self, value):
        self._pBBMultiplier.Value = value

    @property
    def AroonLength(self):
        return int(self._pAroonLength.Value)

    @AroonLength.setter
    def AroonLength(self, value):
        self._pAroonLength.Value = value

    @property
    def AroonConfirmation(self):
        return float(self._pAroonConfirmation.Value)

    @AroonConfirmation.setter
    def AroonConfirmation(self, value):
        self._pAroonConfirmation.Value = value

    @property
    def AroonStop(self):
        return float(self._pAroonStop.Value)

    @AroonStop.setter
    def AroonStop(self, value):
        self._pAroonStop.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._mean = None
        self._deviation = None

        self._highs = []

    def OnReseted(self):
        super(bollinger_aroon_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bollinger_aroon_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BBLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BBLength
        if self.BBLength < 2 or self.BBMultiplier <= 0:
            raise InvalidOperationException("Positive band parameters are required.")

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

        mean = self._candle_value(self._mean,candle)
        deviation = self._candle_value(self._deviation,candle)
        self._highs = (self._highs+[float(candle.HighPrice)])[-self.AroonLength:]
        if not self._mean.IsFormed or not self._deviation.IsFormed or len(self._highs) < self.AroonLength:
            return
        age = self._highs[::-1].index(max(self._highs))
        up = 100.0*(self.AroonLength-age)/self.AroonLength
        self._trade_signals(float(candle.ClosePrice) < mean-self.BBMultiplier*deviation and up > self.AroonConfirmation,False,
            float(candle.ClosePrice) >= mean+self.BBMultiplier*deviation or up < self.AroonStop,False)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        position = float(self.Position)
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            return
        direction = 1 if buy else -1 if sell else 0
        if direction != 0 and position == 0:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            return


    def CreateClone(self):
        return bollinger_aroon_strategy()
