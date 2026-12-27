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
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class rsi_dynamic_overbought_oversold_strategy(Strategy):
    def __init__(self):
        super(rsi_dynamic_overbought_oversold_strategy, self).__init__()
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pMovingAvgPeriod = self.Param("MovingAvgPeriod", 50).SetDisplay("Moving Avg Period", "Moving Avg Period", "Strategy")
        self._pStdDevMultiplier = self.Param("StdDevMultiplier", 2.0).SetDisplay("Std Dev Multiplier", "Std Dev Multiplier", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 48).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def RsiPeriod(self):
        return int(self._pRsiPeriod.Value)

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def MovingAvgPeriod(self):
        return int(self._pMovingAvgPeriod.Value)

    @MovingAvgPeriod.setter
    def MovingAvgPeriod(self, value):
        self._pMovingAvgPeriod.Value = value

    @property
    def StdDevMultiplier(self):
        return float(self._pStdDevMultiplier.Value)

    @StdDevMultiplier.setter
    def StdDevMultiplier(self, value):
        self._pStdDevMultiplier.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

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
        self._cooldown = 0

    def OnReseted(self):
        super(rsi_dynamic_overbought_oversold_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(rsi_dynamic_overbought_oversold_strategy, self).OnStarted2(time)
        self._reset_state()
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._price_mean = SimpleMovingAverage()
        self._price_mean.Length = self.MovingAvgPeriod
        self._rsi_mean = SimpleMovingAverage()
        self._rsi_mean.Length = self.MovingAvgPeriod
        self._rsi_deviation = StandardDeviation()
        self._rsi_deviation.Length = self.MovingAvgPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._price_mean)
            self._plot(self.CreateChartArea(), self._rsi)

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
        rsi = self._candle_value(self._rsi, candle)
        price_mean = self._candle_value(self._price_mean, candle)
        if not self._rsi.IsFormed:
            return
        mean = self._number_value(self._rsi_mean, rsi, candle.OpenTime)
        deviation = self._number_value(self._rsi_deviation, rsi, candle.OpenTime)
        if not self._price_mean.IsFormed or not self._rsi_mean.IsFormed or not self._rsi_deviation.IsFormed:
            return
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade or cooling:
            return
        price = float(candle.ClosePrice)
        if self.Position != 0:
            if (rsi >= mean or price < price_mean*.995) if self.Position > 0 else (rsi <= mean or price > price_mean*1.005):
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        side = 1 if rsi <= max(mean-self.StdDevMultiplier*deviation,15) and price >= price_mean*.995 else -1 if rsi >= min(mean+self.StdDevMultiplier*deviation,85) and price <= price_mean*1.005 else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return rsi_dynamic_overbought_oversold_strategy()
