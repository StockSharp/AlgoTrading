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
from StockSharp.Algo.Indicators import RelativeStrengthIndex, CommodityChannelIndex, WilliamsR
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class rsi_cci_williams_r_strategy(Strategy):
    def __init__(self):
        super(rsi_cci_williams_r_strategy, self).__init__()
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pCciPeriod = self.Param("CciPeriod", 20).SetDisplay("Cci Period", "Cci Period", "Strategy")
        self._pWilliamsRPeriod = self.Param("WilliamsRPeriod", 14).SetDisplay("Williams RPeriod", "Williams RPeriod", "Strategy")
        self._pRsiOversold = self.Param("RsiOversold", 30.0).SetDisplay("Rsi Oversold", "Rsi Oversold", "Strategy")
        self._pRsiOverbought = self.Param("RsiOverbought", 70.0).SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy")
        self._pCciOversold = self.Param("CciOversold", -100.0).SetDisplay("Cci Oversold", "Cci Oversold", "Strategy")
        self._pCciOverbought = self.Param("CciOverbought", 100.0).SetDisplay("Cci Overbought", "Cci Overbought", "Strategy")
        self._pWilliamsOversold = self.Param("WilliamsOversold", -80.0).SetDisplay("Williams Oversold", "Williams Oversold", "Strategy")
        self._pWilliamsOverbought = self.Param("WilliamsOverbought", -20.0).SetDisplay("Williams Overbought", "Williams Overbought", "Strategy")
        self._pTakeProfitPercent = self.Param("TakeProfitPercent", 2.0).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 1.0).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(45))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def RsiPeriod(self):
        return self._pRsiPeriod.Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def CciPeriod(self):
        return self._pCciPeriod.Value

    @CciPeriod.setter
    def CciPeriod(self, value):
        self._pCciPeriod.Value = value

    @property
    def WilliamsRPeriod(self):
        return self._pWilliamsRPeriod.Value

    @WilliamsRPeriod.setter
    def WilliamsRPeriod(self, value):
        self._pWilliamsRPeriod.Value = value

    @property
    def RsiOversold(self):
        return float(self._pRsiOversold.Value)

    @RsiOversold.setter
    def RsiOversold(self, value):
        self._pRsiOversold.Value = value

    @property
    def RsiOverbought(self):
        return float(self._pRsiOverbought.Value)

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._pRsiOverbought.Value = value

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
    def WilliamsOversold(self):
        return float(self._pWilliamsOversold.Value)

    @WilliamsOversold.setter
    def WilliamsOversold(self, value):
        self._pWilliamsOversold.Value = value

    @property
    def WilliamsOverbought(self):
        return float(self._pWilliamsOverbought.Value)

    @WilliamsOverbought.setter
    def WilliamsOverbought(self, value):
        self._pWilliamsOverbought.Value = value

    @property
    def TakeProfitPercent(self):
        return float(self._pTakeProfitPercent.Value)

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._pTakeProfitPercent.Value = value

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
        return [] if self.Security is None else [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._bars = []
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._capacity = 0

    def OnReseted(self):
        super(rsi_cci_williams_r_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(rsi_cci_williams_r_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.RsiPeriod, self.CciPeriod, self.WilliamsRPeriod)*3+8)
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._cci = CommodityChannelIndex()
        self._cci.Length = self.CciPeriod
        self._williams = WilliamsR()
        self._williams.Length = self.WilliamsRPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()

        self.StartProtection(Unit(Decimal(self.TakeProfitPercent), UnitTypes.Percent), Unit(Decimal(self.StopLossPercent), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._rsi)
            self._plot(self.CreateChartArea(), self._cci)
            self._plot(self.CreateChartArea(), self._williams)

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
        self._bars.append(candle)
        if len(self._bars) > self._capacity:
            self._bars.pop(0)
        rsi = self._candle_value(self._rsi, candle)
        cci = self._candle_value(self._cci, candle)
        williams = self._candle_value(self._williams, candle)
        if not all(x.IsFormed for x in (self._rsi, self._cci, self._williams)) or not self._can_trade or self.Position != 0:
            return
        if rsi < self.RsiOversold and cci < self.CciOversold and williams < self.WilliamsOversold:
            self._apply_target(self.Volume)
        elif rsi > self.RsiOverbought and cci > self.CciOverbought and williams > self.WilliamsOverbought:
            self._apply_target(Decimal.Negate(self.Volume))

    def CreateClone(self):
        return rsi_cci_williams_r_strategy()
