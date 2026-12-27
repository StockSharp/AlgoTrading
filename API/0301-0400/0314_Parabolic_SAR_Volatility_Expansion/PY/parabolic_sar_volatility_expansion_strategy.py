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


class parabolic_sar_volatility_expansion_strategy(Strategy):
    def __init__(self):
        super(parabolic_sar_volatility_expansion_strategy, self).__init__()
        self._pSarAf = self.Param("SarAf", 0.02).SetDisplay("Sar Af", "Sar Af", "Strategy")
        self._pSarMaxAf = self.Param("SarMaxAf", 0.2).SetDisplay("Sar Max Af", "Sar Max Af", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pVolatilityExpansionFactor = self.Param("VolatilityExpansionFactor", 2.0).SetDisplay("Volatility Expansion Factor", "Volatility Expansion Factor", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 84).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def SarAf(self):
        return float(self._pSarAf.Value)

    @SarAf.setter
    def SarAf(self, value):
        self._pSarAf.Value = value

    @property
    def SarMaxAf(self):
        return float(self._pSarMaxAf.Value)

    @SarMaxAf.setter
    def SarMaxAf(self, value):
        self._pSarMaxAf.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def VolatilityExpansionFactor(self):
        return float(self._pVolatilityExpansionFactor.Value)

    @VolatilityExpansionFactor.setter
    def VolatilityExpansionFactor(self, value):
        self._pVolatilityExpansionFactor.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def StopLossPercent(self):
        return float(self._pStopLossPercent.Value)

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._pStopLossPercent.Value = value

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
        super(parabolic_sar_volatility_expansion_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(parabolic_sar_volatility_expansion_strategy, self).OnStarted2(time)
        self._reset_state()
        self._sar = ParabolicSar()
        self._sar.Acceleration = Decimal(self.SarAf)
        self._sar.AccelerationStep = Decimal(self.SarAf)
        self._sar.AccelerationMax = Decimal(self.SarMaxAf)
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.AtrPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.AtrPeriod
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
            self._plot(area, self._sar)
            self._plot(self.CreateChartArea(), self._atr)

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
        line = self._candle_value(self._sar,candle)
        atr = self._candle_value(self._atr,candle)
        if not self._atr.IsFormed:
            return
        mean = self._number_value(self._mean,atr,candle.OpenTime)
        deviation = self._number_value(self._deviation,atr,candle.OpenTime)
        if not self._sar.IsFormed or not self._mean.IsFormed or not self._deviation.IsFormed:
            return
        expanding = atr >= mean+self.VolatilityExpansionFactor*deviation
        price = float(candle.ClosePrice)
        self._trade_signals(expanding and price > line,expanding and price < line,price <= line or not expanding,price >= line or not expanding)

    def _trade_signals(self, long_signal, short_signal, close_long, close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if close_long if self.Position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
            return
        if cooling:
            return
        side = 1 if long_signal else -1 if short_signal else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return parabolic_sar_volatility_expansion_strategy()
