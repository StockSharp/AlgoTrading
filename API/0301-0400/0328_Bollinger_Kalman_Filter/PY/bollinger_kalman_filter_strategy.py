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


class bollinger_kalman_filter_strategy(Strategy):
    def __init__(self):
        super(bollinger_kalman_filter_strategy, self).__init__()
        self._pBollingerLength = self.Param("BollingerLength", 20).SetDisplay("Bollinger Length", "Bollinger Length", "Strategy")
        self._pBollingerDeviation = self.Param("BollingerDeviation", 2.0).SetDisplay("Bollinger Deviation", "Bollinger Deviation", "Strategy")
        self._pKalmanQ = self.Param("KalmanQ", 0.01).SetDisplay("Kalman Q", "Kalman Q", "Strategy")
        self._pKalmanR = self.Param("KalmanR", 0.1).SetDisplay("Kalman R", "Kalman R", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalCooldownBars = self.Param("SignalCooldownBars", 3).SetDisplay("Signal Cooldown Bars", "Signal Cooldown Bars", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def BollingerLength(self):
        return int(self._pBollingerLength.Value)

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
    def KalmanQ(self):
        return float(self._pKalmanQ.Value)

    @KalmanQ.setter
    def KalmanQ(self, value):
        self._pKalmanQ.Value = value

    @property
    def KalmanR(self):
        return float(self._pKalmanR.Value)

    @KalmanR.setter
    def KalmanR(self, value):
        self._pKalmanR.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SignalCooldownBars(self):
        return int(self._pSignalCooldownBars.Value)

    @SignalCooldownBars.setter
    def SignalCooldownBars(self, value):
        self._pSignalCooldownBars.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._previous = None

    def OnReseted(self):
        super(bollinger_kalman_filter_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bollinger_kalman_filter_strategy, self).OnStarted2(time)
        self._reset_state()
        self._bands = BollingerBands()
        self._bands.Length = self.BollingerLength
        self._bands.Width = Decimal(self.BollingerDeviation)
        self._kalman = KalmanFilter()
        self._kalman.ProcessNoise = Decimal(self.KalmanQ)
        self._kalman.MeasurementNoise = Decimal(self.KalmanR)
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
            self._plot(area, self._bands)
            self._plot(area, self._kalman)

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
        bands = process_candle(self._bands,candle)
        estimate = self._candle_value(self._kalman,candle)
        prior = self._previous
        if self._kalman.IsFormed:
            self._previous = estimate
        if not self._bands.IsFormed or not self._kalman.IsFormed or prior is None or bands.MovingAverage is None or bands.UpBand is None or bands.LowBand is None:
            return
        middle,high,low = float(bands.MovingAverage),float(bands.UpBand),float(bands.LowBand)
        self._trade_signals(float(candle.LowPrice) <= low and estimate > prior,float(candle.HighPrice) >= high and estimate < prior,
            float(candle.ClosePrice) >= middle,float(candle.ClosePrice) <= middle)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if not cooling and side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars
            return
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.SignalCooldownBars
        elif not cooling and side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars

    def CreateClone(self):
        return bollinger_kalman_filter_strategy()
