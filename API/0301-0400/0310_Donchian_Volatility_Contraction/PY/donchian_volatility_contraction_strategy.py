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


class donchian_volatility_contraction_strategy(Strategy):
    def __init__(self):
        super(donchian_volatility_contraction_strategy, self).__init__()
        self._pDonchianPeriod = self.Param("DonchianPeriod", 20).SetDisplay("Donchian Period", "Donchian Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pVolatilityFactor = self.Param("VolatilityFactor", 2.0).SetDisplay("Volatility Factor", "Volatility Factor", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 72).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 2.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def DonchianPeriod(self):
        return int(self._pDonchianPeriod.Value)

    @DonchianPeriod.setter
    def DonchianPeriod(self, value):
        self._pDonchianPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def VolatilityFactor(self):
        return float(self._pVolatilityFactor.Value)

    @VolatilityFactor.setter
    def VolatilityFactor(self, value):
        self._pVolatilityFactor.Value = value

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
        self._upper = self._lower = self._width = self._average = self._deviation = 0.0
        self._previous_ready = False

    def OnReseted(self):
        super(donchian_volatility_contraction_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(donchian_volatility_contraction_strategy, self).OnStarted2(time)
        self._reset_state()
        self._high = Highest()
        self._high.Length = self.DonchianPeriod
        self._low = Lowest()
        self._low.Length = self.DonchianPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.DonchianPeriod
        self._sd = StandardDeviation()
        self._sd.Length = self.DonchianPeriod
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
            self._plot(area, self._high)
            self._plot(area, self._low)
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
        upper = self._number_value(self._high,float(candle.HighPrice),candle.OpenTime)
        lower = self._number_value(self._low,float(candle.LowPrice),candle.OpenTime)
        atr = self._candle_value(self._atr,candle)
        width = upper-lower
        mean = deviation = 0.0
        if self._high.IsFormed and self._low.IsFormed:
            mean = self._number_value(self._mean,width,candle.OpenTime)
            deviation = self._number_value(self._sd,width,candle.OpenTime)
        ready = self._previous_ready and self._atr.IsFormed
        contraction = self._width <= max(self._average-self.VolatilityFactor*self._deviation,float(self.Security.PriceStep or Decimal(0)))
        middle = (self._upper+self._lower)/2.0
        price = float(candle.ClosePrice)
        go_long = contraction and price >= self._upper+atr*0.05
        go_short = contraction and price <= self._lower-atr*0.05
        self._upper,self._lower,self._width = upper,lower,width
        self._average,self._deviation = mean,deviation
        self._previous_ready = self._mean.IsFormed and self._sd.IsFormed
        if ready:
            self._trade_signals(go_long,go_short,price <= middle,price >= middle)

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
        return donchian_volatility_contraction_strategy()
