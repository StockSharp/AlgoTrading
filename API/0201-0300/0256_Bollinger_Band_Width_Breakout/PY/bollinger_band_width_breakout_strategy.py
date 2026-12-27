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
from StockSharp.Algo.Indicators import StandardDeviation, SimpleMovingAverage, AverageTrueRange
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class bollinger_band_width_breakout_strategy(Strategy):
    def __init__(self):
        super(bollinger_band_width_breakout_strategy, self).__init__()
        self._pBollingerLength = self.Param("BollingerLength", 20).SetDisplay("Bollinger Length", "Bollinger Length", "Strategy")
        self._pBollingerDeviation = self.Param("BollingerDeviation", 2.0).SetDisplay("Bollinger Deviation", "Bollinger Deviation", "Strategy")
        self._pAvgPeriod = self.Param("AvgPeriod", 20).SetDisplay("Avg Period", "Avg Period", "Strategy")
        self._pMultiplier = self.Param("Multiplier", 2.0).SetDisplay("Multiplier", "Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pStopMultiplier = self.Param("StopMultiplier", 2).SetDisplay("Stop Multiplier", "Stop Multiplier", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._on_fill

    @property
    def BollingerLength(self):
        return self._pBollingerLength.Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._pBollingerLength.Value = value

    @property
    def BollingerDeviation(self):
        return float(self._pBollingerDeviation.Value)

    @BollingerDeviation.setter
    def BollingerDeviation(self, value):
        self._pBollingerDeviation.Value = value

    @property
    def AvgPeriod(self):
        return self._pAvgPeriod.Value

    @AvgPeriod.setter
    def AvgPeriod(self, value):
        self._pAvgPeriod.Value = value

    @property
    def Multiplier(self):
        return float(self._pMultiplier.Value)

    @Multiplier.setter
    def Multiplier(self, value):
        self._pMultiplier.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def StopMultiplier(self):
        return self._pStopMultiplier.Value

    @StopMultiplier.setter
    def StopMultiplier(self, value):
        self._pStopMultiplier.Value = value

    def GetWorkingSecurities(self):
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._entry_price = 0.0
        self._filled_position = 0.0
        self._samples = []
        self._entry_atr = 0.0

    def OnReseted(self):
        super(bollinger_band_width_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bollinger_band_width_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.BollingerLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)
            self._plot(self.CreateChartArea(), self._deviation)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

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

    def _on_fill(self, strategy, trade):
        position = float(self.Position)
        if position == 0:
            self._entry_price = 0.0
        elif self._filled_position == 0 or (position > 0) != (self._filled_position > 0):
            self._entry_price = float(trade.Trade.TradePrice)
        elif abs(position) > abs(self._filled_position):
            self._entry_price = (self._entry_price*abs(self._filled_position)+float(trade.Trade.TradePrice)*float(trade.Trade.TradeVolume))/abs(position)
        self._filled_position = position

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        deviation = self._candle_value(self._deviation, candle)
        average_price = self._candle_value(self._average, candle)
        atr = self._candle_value(self._atr, candle)
        if not all(x.IsFormed for x in (self._deviation, self._average, self._atr)):
            return
        indicator_value = 2*self.BollingerDeviation*deviation
        value = indicator_value
        self._samples.append(value)
        if len(self._samples) > self.AvgPeriod:
            self._samples.pop(0)
        if len(self._samples) < self.AvgPeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        lower, upper = mean-self.Multiplier*sd, mean+self.Multiplier*sd
        if not self._can_trade:
            return
        if self.Position != 0:
            if value <= mean or (1 if self.Position > 0 else -1)*(float(candle.ClosePrice)-self._entry_price) <= -self.StopMultiplier*self._entry_atr:
                self._apply_target(0)
            return
        if sd <= 0:
            return
        side = (1 if float(candle.ClosePrice) > average_price else -1 if float(candle.ClosePrice) < average_price else 0) if value > upper else 0
        if side == 0:
            return
        self._entry_atr = atr
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return bollinger_band_width_breakout_strategy()
