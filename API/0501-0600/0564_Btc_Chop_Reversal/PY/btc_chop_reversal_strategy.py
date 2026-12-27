import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class btc_chop_reversal_strategy(Strategy):
    def __init__(self):
        super(btc_chop_reversal_strategy, self).__init__()
        self._pEmaPeriod = self.Param("EmaPeriod", 23).SetDisplay("Ema Period", "Ema Period", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 55).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 4.4).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 9).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pRsiOverbought = self.Param("RsiOverbought", 68).SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy")
        self._pRsiOversold = self.Param("RsiOversold", 28).SetDisplay("Rsi Oversold", "Rsi Oversold", "Strategy")
        self._pMacdFast = self.Param("MacdFast", 14).SetDisplay("Macd Fast", "Macd Fast", "Strategy")
        self._pMacdSlow = self.Param("MacdSlow", 44).SetDisplay("Macd Slow", "Macd Slow", "Strategy")
        self._pMacdSignal = self.Param("MacdSignal", 3).SetDisplay("Macd Signal", "Macd Signal", "Strategy")
        self._pTakeProfitPercent = self.Param("TakeProfitPercent", 0.75).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy")
        self._pStopLossPercent = self.Param("StopLossPercent", 0.4).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pVolumeLength = self.Param("VolumeLength", 16).SetDisplay("Volume Length", "Volume Length", "Strategy")
        self._pSellSpikeMultiplier = self.Param("SellSpikeMultiplier", 1.5).SetDisplay("Sell Spike Multiplier", "Sell Spike Multiplier", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def EmaPeriod(self):
        return int(self._pEmaPeriod.Value)

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._pEmaPeriod.Value = value

    @property
    def AtrLength(self):
        return int(self._pAtrLength.Value)

    @AtrLength.setter
    def AtrLength(self, value):
        self._pAtrLength.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def RsiOverbought(self):
        return int(self._pRsiOverbought.Value)

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._pRsiOverbought.Value = value

    @property
    def RsiOversold(self):
        return int(self._pRsiOversold.Value)

    @RsiOversold.setter
    def RsiOversold(self, value):
        self._pRsiOversold.Value = value

    @property
    def MacdFast(self):
        return int(self._pMacdFast.Value)

    @MacdFast.setter
    def MacdFast(self, value):
        self._pMacdFast.Value = value

    @property
    def MacdSlow(self):
        return int(self._pMacdSlow.Value)

    @MacdSlow.setter
    def MacdSlow(self, value):
        self._pMacdSlow.Value = value

    @property
    def MacdSignal(self):
        return int(self._pMacdSignal.Value)

    @MacdSignal.setter
    def MacdSignal(self, value):
        self._pMacdSignal.Value = value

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

    @property
    def VolumeLength(self):
        return int(self._pVolumeLength.Value)

    @VolumeLength.setter
    def VolumeLength(self, value):
        self._pVolumeLength.Value = value

    @property
    def SellSpikeMultiplier(self):
        return float(self._pSellSpikeMultiplier.Value)

    @SellSpikeMultiplier.setter
    def SellSpikeMultiplier(self, value):
        self._pSellSpikeMultiplier.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._previous_histogram = None

    def OnReseted(self):
        super(btc_chop_reversal_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(btc_chop_reversal_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        self._volume = SimpleMovingAverage()
        self._volume.Length = self.VolumeLength
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.MacdFast
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.MacdSlow
        self._signal = ExponentialMovingAverage()
        self._signal.Length = self.MacdSignal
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
            self._plot(area, self._ema)
            self._plot(self.CreateChartArea(), self._rsi)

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
        ema = self._candle_value(self._ema, candle)
        atr = self._candle_value(self._atr, candle)
        rsi = self._candle_value(self._rsi, candle)
        volume = self._number_value(self._volume, float(candle.TotalVolume), candle.OpenTime)
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        macd_is_formed = self._fast.IsFormed and self._slow.IsFormed
        macd = fast - slow
        signal = self._number_value(self._signal, macd, candle.OpenTime) if macd_is_formed else 0.0
        previous = self._previous_histogram
        histogram = macd - signal
        self._previous_histogram = histogram if self._signal.IsFormed else None
        if not self._ema.IsFormed or not self._atr.IsFormed or not self._rsi.IsFormed or not self._volume.IsFormed or not self._fast.IsFormed or not self._slow.IsFormed:
            return
        if previous is None or not self._signal.IsFormed:
            return
        span = float(candle.HighPrice - candle.LowPrice)
        sell_pressure = 0.0 if span == 0 else float(candle.TotalVolume) * float(candle.HighPrice - candle.ClosePrice) / span
        is_buy = float(candle.LowPrice) < ema - atr * self.AtrMultiplier and rsi < self.RsiOversold and histogram > previous and candle.ClosePrice > candle.OpenPrice and sell_pressure <= volume * self.SellSpikeMultiplier
        is_sell = float(candle.HighPrice) > ema + atr * self.AtrMultiplier and rsi > self.RsiOverbought and histogram < previous and candle.ClosePrice < candle.OpenPrice
        if not self._can_trade:
            return
        if is_buy and self.Position <= 0:
            self._apply_target(self.Volume)
        elif is_sell and self.Position >= 0:
            self._apply_target(Decimal.Negate(self.Volume))

    def CreateClone(self):
        return btc_chop_reversal_strategy()
