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


class donchian_hurst_strategy(Strategy):
    def __init__(self):
        super(donchian_hurst_strategy, self).__init__()
        self._pDonchianPeriod = self.Param("DonchianPeriod", 20).SetDisplay("Donchian Period", "Donchian Period", "Strategy")
        self._pHurstPeriod = self.Param("HurstPeriod", 100).SetDisplay("Hurst Period", "Hurst Period", "Strategy")
        self._pHurstThreshold = self.Param("HurstThreshold", 0.5).SetDisplay("Hurst Threshold", "Hurst Threshold", "Strategy")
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
    def HurstPeriod(self):
        return int(self._pHurstPeriod.Value)

    @HurstPeriod.setter
    def HurstPeriod(self, value):
        self._pHurstPeriod.Value = value

    @property
    def HurstThreshold(self):
        return float(self._pHurstThreshold.Value)

    @HurstThreshold.setter
    def HurstThreshold(self, value):
        self._pHurstThreshold.Value = value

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
        self._previous_high = self._previous_low = None

    def OnReseted(self):
        super(donchian_hurst_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(donchian_hurst_strategy, self).OnStarted2(time)
        self._reset_state()
        self._high = Highest()
        self._high.Length = self.DonchianPeriod
        self._low = Lowest()
        self._low.Length = self.DonchianPeriod
        self._fractal = FractalDimension()
        self._fractal.Length = self.HurstPeriod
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
            self._plot(self.CreateChartArea(), self._fractal)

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
        high = self._number_value(self._high,float(candle.HighPrice),candle.OpenTime)
        low = self._number_value(self._low,float(candle.LowPrice),candle.OpenTime)
        dimension = self._candle_value(self._fractal,candle)
        upper,lower = self._previous_high,self._previous_low
        if self._high.IsFormed and self._low.IsFormed:
            self._previous_high,self._previous_low = high,low
        if not self._fractal.IsFormed or upper is None or lower is None:
            return
        persistent = 2.0-dimension > self.HurstThreshold
        price = float(candle.ClosePrice)
        self._trade_signals(persistent and price > upper,persistent and price < lower,price < (upper+lower)/2.0,price > (upper+lower)/2.0)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            return
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)

    def CreateClone(self):
        return donchian_hurst_strategy()
