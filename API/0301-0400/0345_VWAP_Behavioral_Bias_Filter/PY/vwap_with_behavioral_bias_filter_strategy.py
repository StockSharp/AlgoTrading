import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)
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


class vwap_with_behavioral_bias_filter_strategy(Strategy):
    def __init__(self):
        super(vwap_with_behavioral_bias_filter_strategy, self).__init__()
        self._pBiasThreshold = self.Param("BiasThreshold", 0.5).SetDisplay("Bias Threshold", "Bias Threshold", "Strategy")
        self._pBiasWindowSize = self.Param("BiasWindowSize", 20).SetDisplay("Bias Window Size", "Bias Window Size", "Strategy")
        self._pStopLoss = self.Param("StopLoss", 2.0).SetDisplay("Stop Loss", "Stop Loss", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def BiasThreshold(self):
        return float(self._pBiasThreshold.Value)

    @BiasThreshold.setter
    def BiasThreshold(self, value):
        self._pBiasThreshold.Value = value

    @property
    def BiasWindowSize(self):
        return int(self._pBiasWindowSize.Value)

    @BiasWindowSize.setter
    def BiasWindowSize(self, value):
        self._pBiasWindowSize.Value = value

    @property
    def StopLoss(self):
        return float(self._pStopLoss.Value)

    @StopLoss.setter
    def StopLoss(self, value):
        self._pStopLoss.Value = value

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
        self._vwap_line = None
        self._pending_order = None
        self._weighted = self._volume = 0.0
        self._movements = []

    def OnReseted(self):
        super(vwap_with_behavioral_bias_filter_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(vwap_with_behavioral_bias_filter_strategy, self).OnStarted2(time)
        self._reset_state()

        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(0, UnitTypes.Absolute), Unit(Decimal(self.StopLoss), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._vwap_line = area.Chart.CreateLineElement()
            self._vwap_line.FullTitle = "VWAP"
            area.Chart.AddElement(area, self._vwap_line)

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._weighted += (float(candle.HighPrice)+float(candle.LowPrice)+float(candle.ClosePrice))/3.0*float(candle.TotalVolume)
        self._volume += float(candle.TotalVolume)
        vwap = self._weighted/self._volume if self._volume > 0 else float(candle.ClosePrice)
        if self._vwap_line is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(candle.OpenTime).Add(self._vwap_line, float(vwap), float("nan"))
            chart.Draw(data)
        price,opening = float(candle.ClosePrice),float(candle.OpenPrice)
        self._movements.append((price-opening)/opening*100.0 if opening != 0 else 0.0)
        self._movements = self._movements[-self.BiasWindowSize:]
        if len(self._movements) < 5:
            return
        recent = sum(self._movements[-5:])
        mean = sum(self._movements)/len(self._movements)
        volatility = sum((x-mean)**2 for x in self._movements)/len(self._movements)
        volatility = volatility**0.5
        run = max_run = 0
        sign = lambda x: (x > 0)-(x < 0)
        for i in range(1,len(self._movements)):
            run = run+1 if self._movements[i-1] != 0 and sign(self._movements[i]) == sign(self._movements[i-1]) else 0
            max_run = max(max_run,run)
        span = float(candle.HighPrice)-float(candle.LowPrice)
        body = abs(price-opening)/span if span > 0 else 0.0
        score = max(-1.0,min(1.0,max(-0.5,min(0.5,recent/2.0))+sign(recent)*min(0.3,volatility/10.0)+sign(recent)*min(0.2,max_run/10.0)+(1 if price > opening else -1)*body*0.2))
        self._trade_signals(price < vwap and score < -self.BiasThreshold,price > vwap and score > self.BiasThreshold,price > vwap,price < vwap)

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
        return vwap_with_behavioral_bias_filter_strategy()
