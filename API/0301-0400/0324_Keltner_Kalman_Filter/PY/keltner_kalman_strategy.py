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


class keltner_kalman_strategy(Strategy):
    def __init__(self):
        super(keltner_kalman_strategy, self).__init__()
        self._pEmaPeriod = self.Param("EmaPeriod", 20).SetDisplay("Ema Period", "Ema Period", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 2.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pKalmanProcessNoise = self.Param("KalmanProcessNoise", 0.01).SetDisplay("Kalman Process Noise", "Kalman Process Noise", "Strategy")
        self._pKalmanMeasurementNoise = self.Param("KalmanMeasurementNoise", 0.1).SetDisplay("Kalman Measurement Noise", "Kalman Measurement Noise", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def EmaPeriod(self):
        return int(self._pEmaPeriod.Value)

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._pEmaPeriod.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def KalmanProcessNoise(self):
        return float(self._pKalmanProcessNoise.Value)

    @KalmanProcessNoise.setter
    def KalmanProcessNoise(self, value):
        self._pKalmanProcessNoise.Value = value

    @property
    def KalmanMeasurementNoise(self):
        return float(self._pKalmanMeasurementNoise.Value)

    @KalmanMeasurementNoise.setter
    def KalmanMeasurementNoise(self, value):
        self._pKalmanMeasurementNoise.Value = value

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
        self._estimates = []

    def OnReseted(self):
        super(keltner_kalman_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(keltner_kalman_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._kalman = KalmanFilter()
        self._kalman.ProcessNoise = Decimal(self.KalmanProcessNoise)
        self._kalman.MeasurementNoise = Decimal(self.KalmanMeasurementNoise)
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(2.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        mean = self._candle_value(self._ema,candle)
        atr = self._candle_value(self._atr,candle)
        estimate = self._candle_value(self._kalman,candle)
        self._estimates.append(estimate)
        self._estimates = self._estimates[-10:]
        if not self._ema.IsFormed or not self._atr.IsFormed or not self._kalman.IsFormed or len(self._estimates) < 10:
            return
        slope = sum((i-4.5)*v for i,v in enumerate(self._estimates))/82.5
        price = float(candle.ClosePrice)
        self._trade_signals(price > mean+self.AtrMultiplier*atr and slope > 0,
            price < mean-self.AtrMultiplier*atr and slope < 0,
            price <= mean or slope <= 0,price >= mean or slope >= 0)

    def _trade_signals(self,buy,sell,close_long,close_short):
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
        elif side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def CreateClone(self):
        return keltner_kalman_strategy()
