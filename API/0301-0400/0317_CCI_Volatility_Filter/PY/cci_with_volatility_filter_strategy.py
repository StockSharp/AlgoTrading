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


class cci_with_volatility_filter_strategy(Strategy):
    def __init__(self):
        super(cci_with_volatility_filter_strategy, self).__init__()
        self._pCciPeriod = self.Param("CciPeriod", 20).SetDisplay("Cci Period", "Cci Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pCciOversold = self.Param("CciOversold", -100.0).SetDisplay("Cci Oversold", "Cci Oversold", "Strategy")
        self._pCciOverbought = self.Param("CciOverbought", 100.0).SetDisplay("Cci Overbought", "Cci Overbought", "Strategy")
        self._pSignalCooldownBars = self.Param("SignalCooldownBars", 24).SetDisplay("Signal Cooldown Bars", "Signal Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CciPeriod(self):
        return int(self._pCciPeriod.Value)

    @CciPeriod.setter
    def CciPeriod(self, value):
        self._pCciPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def CciOversold(self):
        return float(self._pCciOversold.Value)

    @CciOversold.setter
    def CciOversold(self, value):
        self._pCciOversold.Value = value

    @property
    def CciOverbought(self):
        return float(self._pCciOverbought.Value)

    @CciOverbought.setter
    def CciOverbought(self, value):
        self._pCciOverbought.Value = value

    @property
    def SignalCooldownBars(self):
        return int(self._pSignalCooldownBars.Value)

    @SignalCooldownBars.setter
    def SignalCooldownBars(self, value):
        self._pSignalCooldownBars.Value = value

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
        super(cci_with_volatility_filter_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(cci_with_volatility_filter_strategy, self).OnStarted2(time)
        self._reset_state()
        self._cci = CommodityChannelIndex()
        self._cci.Length = self.CciPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.AtrPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(1.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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
        cci = self._candle_value(self._cci,candle)
        atr = self._candle_value(self._atr,candle)
        if not self._atr.IsFormed:
            return
        mean = self._number_value(self._mean,atr,candle.OpenTime)
        if not self._cci.IsFormed or not self._mean.IsFormed:
            return
        allowed = mean <= 0 or atr <= mean*10
        self._trade_signals(allowed and cci <= self.CciOversold,allowed and cci >= self.CciOverbought,False,False)

    def _trade_signals(self, long_signal, short_signal, close_long, close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        if self.Position != 0:
            if close_long if self.Position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.SignalCooldownBars
            return
        if cooling:
            return
        side = 1 if long_signal else -1 if short_signal else 0
        if side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars

    def CreateClone(self):
        return cci_with_volatility_filter_strategy()
