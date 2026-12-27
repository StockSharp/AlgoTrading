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
from StockSharp.Algo.Indicators import ExponentialMovingAverage
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class macd_slope_breakout_strategy(Strategy):
    def __init__(self):
        super(macd_slope_breakout_strategy, self).__init__()
        self._pFastEma = self.Param("FastEma", 12).SetDisplay("Fast Ema", "Fast Ema", "Strategy")
        self._pSlowEma = self.Param("SlowEma", 26).SetDisplay("Slow Ema", "Slow Ema", "Strategy")
        self._pSignalMa = self.Param("SignalMa", 9).SetDisplay("Signal Ma", "Signal Ma", "Strategy")
        self._pSlopePeriod = self.Param("SlopePeriod", 20).SetDisplay("Slope Period", "Slope Period", "Strategy")
        self._pBreakoutMultiplier = self.Param("BreakoutMultiplier", 2.0).SetDisplay("Breakout Multiplier", "Breakout Multiplier", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 1200).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OrderRegistering += self._record_pending

    @property
    def FastEma(self):
        return self._pFastEma.Value

    @FastEma.setter
    def FastEma(self, value):
        self._pFastEma.Value = value

    @property
    def SlowEma(self):
        return self._pSlowEma.Value

    @SlowEma.setter
    def SlowEma(self, value):
        self._pSlowEma.Value = value

    @property
    def SignalMa(self):
        return self._pSignalMa.Value

    @SignalMa.setter
    def SignalMa(self, value):
        self._pSignalMa.Value = value

    @property
    def SlopePeriod(self):
        return self._pSlopePeriod.Value

    @SlopePeriod.setter
    def SlopePeriod(self, value):
        self._pSlopePeriod.Value = value

    @property
    def BreakoutMultiplier(self):
        return float(self._pBreakoutMultiplier.Value)

    @BreakoutMultiplier.setter
    def BreakoutMultiplier(self, value):
        self._pBreakoutMultiplier.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

    @property
    def CooldownBars(self):
        return self._pCooldownBars.Value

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
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._samples = []
        self._cooldown = 0
        self._previous_value = None

    def OnReseted(self):
        super(macd_slope_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(macd_slope_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEma
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEma
        self._signal = ExponentialMovingAverage()
        self._signal.Length = self.SignalMa
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quote = Subscription(DataType.Level1, self.Security)
            quote.MarketData.BuildField = field
            self.SubscribeLevel1(quote).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)
            self._plot(self.CreateChartArea(), self._signal)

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

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        if not self._fast.IsFormed or not self._slow.IsFormed:
            return
        macd = fast-slow
        signal = self._number_value(self._signal, macd, candle.OpenTime)
        if not self._signal.IsFormed:
            return
        indicator_value = macd-signal
        previous = self._previous_value
        self._previous_value = indicator_value
        if previous is None:
            return
        value = indicator_value-previous
        self._samples.append(value)
        if len(self._samples) > self.SlopePeriod:
            self._samples.pop(0)
        if len(self._samples) < self.SlopePeriod:
            return
        mean = sum(self._samples)/len(self._samples)
        sd = Math.Sqrt(sum((v-mean)**2 for v in self._samples)/len(self._samples))
        lower, upper = mean-self.BreakoutMultiplier*sd, mean+self.BreakoutMultiplier*sd
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if value <= mean or indicator_value <= 0 if self.Position > 0 else value >= mean or indicator_value >= 0:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling or sd <= 0:
            return
        side = 1 if value > 0 and value > upper else -1 if value < 0 and value < lower else 0
        if indicator_value <= 0 if side > 0 else indicator_value >= 0:
            side = 0
        if side == 0:
            return
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
        self._cooldown = self.CooldownBars

    def _record_pending(self, order):
        self._pending_order = order

    def CreateClone(self):
        return macd_slope_breakout_strategy()
