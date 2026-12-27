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


class macd_volume_cluster_strategy(Strategy):
    def __init__(self):
        super(macd_volume_cluster_strategy, self).__init__()
        self._pFastMacdPeriod = self.Param("FastMacdPeriod", 12).SetDisplay("Fast Macd Period", "Fast Macd Period", "Strategy")
        self._pSlowMacdPeriod = self.Param("SlowMacdPeriod", 26).SetDisplay("Slow Macd Period", "Slow Macd Period", "Strategy")
        self._pMacdSignalPeriod = self.Param("MacdSignalPeriod", 9).SetDisplay("Macd Signal Period", "Macd Signal Period", "Strategy")
        self._pVolumePeriod = self.Param("VolumePeriod", 20).SetDisplay("Volume Period", "Volume Period", "Strategy")
        self._pVolumeDeviationFactor = self.Param("VolumeDeviationFactor", 2.0).SetDisplay("Volume Deviation Factor", "Volume Deviation Factor", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def FastMacdPeriod(self):
        return int(self._pFastMacdPeriod.Value)

    @FastMacdPeriod.setter
    def FastMacdPeriod(self, value):
        self._pFastMacdPeriod.Value = value

    @property
    def SlowMacdPeriod(self):
        return int(self._pSlowMacdPeriod.Value)

    @SlowMacdPeriod.setter
    def SlowMacdPeriod(self, value):
        self._pSlowMacdPeriod.Value = value

    @property
    def MacdSignalPeriod(self):
        return int(self._pMacdSignalPeriod.Value)

    @MacdSignalPeriod.setter
    def MacdSignalPeriod(self, value):
        self._pMacdSignalPeriod.Value = value

    @property
    def VolumePeriod(self):
        return int(self._pVolumePeriod.Value)

    @VolumePeriod.setter
    def VolumePeriod(self, value):
        self._pVolumePeriod.Value = value

    @property
    def VolumeDeviationFactor(self):
        return float(self._pVolumeDeviationFactor.Value)

    @VolumeDeviationFactor.setter
    def VolumeDeviationFactor(self, value):
        self._pVolumeDeviationFactor.Value = value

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

    def OnReseted(self):
        super(macd_volume_cluster_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(macd_volume_cluster_strategy, self).OnStarted2(time)
        self._reset_state()
        self._macd = MovingAverageConvergenceDivergenceSignal()
        self._macd.Macd.ShortMa.Length = self.FastMacdPeriod
        self._macd.Macd.LongMa.Length = self.SlowMacdPeriod
        self._macd.SignalMa.Length = self.MacdSignalPeriod
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.VolumePeriod
        self._sd = StandardDeviation()
        self._sd.Length = self.VolumePeriod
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
            self._plot(self.CreateChartArea(), self._macd)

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

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        result = process_candle(self._macd,candle)
        mean = self._number_value(self._mean,float(candle.TotalVolume),candle.OpenTime)
        sd = self._number_value(self._sd,float(candle.TotalVolume),candle.OpenTime)
        if not self._macd.IsFormed or not self._mean.IsFormed or not self._sd.IsFormed or result.Macd is None or result.Signal is None:
            return
        macd,signal = float(result.Macd),float(result.Signal)
        spike = float(candle.TotalVolume) > mean+self.VolumeDeviationFactor*sd
        self._trade_signals(macd > signal and spike,macd < signal and spike,macd < signal,macd > signal)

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
        return macd_volume_cluster_strategy()
