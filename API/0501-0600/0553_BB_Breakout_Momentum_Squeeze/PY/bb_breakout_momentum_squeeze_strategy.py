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


class bb_breakout_momentum_squeeze_strategy(Strategy):
    def __init__(self):
        super(bb_breakout_momentum_squeeze_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBbLength = self.Param("BbLength", 14).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pBbMultiplier = self.Param("BbMultiplier", 1.0).SetDisplay("Bb Multiplier", "Bb Multiplier", "Strategy")
        self._pThreshold = self.Param("Threshold", 50.0).SetDisplay("Threshold", "Threshold", "Strategy")
        self._pSqueezeLength = self.Param("SqueezeLength", 20).SetDisplay("Squeeze Length", "Squeeze Length", "Strategy")
        self._pSqueezeBbMultiplier = self.Param("SqueezeBbMultiplier", 2.0).SetDisplay("Squeeze Bb Multiplier", "Squeeze Bb Multiplier", "Strategy")
        self._pKcMultiplier = self.Param("KcMultiplier", 2.0).SetDisplay("Kc Multiplier", "Kc Multiplier", "Strategy")
        self._pAtrLength = self.Param("AtrLength", 30).SetDisplay("Atr Length", "Atr Length", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 1.4).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pRrRatio = self.Param("RrRatio", 1.5).SetDisplay("Rr Ratio", "Rr Ratio", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BbLength(self):
        return int(self._pBbLength.Value)

    @BbLength.setter
    def BbLength(self, value):
        self._pBbLength.Value = value

    @property
    def BbMultiplier(self):
        return float(self._pBbMultiplier.Value)

    @BbMultiplier.setter
    def BbMultiplier(self, value):
        self._pBbMultiplier.Value = value

    @property
    def Threshold(self):
        return float(self._pThreshold.Value)

    @Threshold.setter
    def Threshold(self, value):
        self._pThreshold.Value = value

    @property
    def SqueezeLength(self):
        return int(self._pSqueezeLength.Value)

    @SqueezeLength.setter
    def SqueezeLength(self, value):
        self._pSqueezeLength.Value = value

    @property
    def SqueezeBbMultiplier(self):
        return float(self._pSqueezeBbMultiplier.Value)

    @SqueezeBbMultiplier.setter
    def SqueezeBbMultiplier(self, value):
        self._pSqueezeBbMultiplier.Value = value

    @property
    def KcMultiplier(self):
        return float(self._pKcMultiplier.Value)

    @KcMultiplier.setter
    def KcMultiplier(self, value):
        self._pKcMultiplier.Value = value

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
    def RrRatio(self):
        return float(self._pRrRatio.Value)

    @RrRatio.setter
    def RrRatio(self, value):
        self._pRrRatio.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._previous_bull = self._previous_bear = None
        self._entry_stop = 0.0

    def OnReseted(self):
        super(bb_breakout_momentum_squeeze_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bb_breakout_momentum_squeeze_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength
        self._squeezeMean = SimpleMovingAverage()
        self._squeezeMean.Length = self.SqueezeLength
        self._squeezeDeviation = StandardDeviation()
        self._squeezeDeviation.Length = self.SqueezeLength
        self._kc = ExponentialMovingAverage()
        self._kc.Length = self.SqueezeLength
        self._kcAtr = AverageTrueRange()
        self._kcAtr.Length = self.SqueezeLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._bull_positive = SimpleMovingAverage()
        self._bull_positive.Length = self.BbLength
        self._bull_total = SimpleMovingAverage()
        self._bull_total.Length = self.BbLength
        self._bear_positive = SimpleMovingAverage()
        self._bear_positive.Length = self.BbLength
        self._bear_total = SimpleMovingAverage()
        self._bear_total.Length = self.BbLength
        self._stop_low = SimpleMovingAverage()
        self._stop_low.Length = 3
        self._stop_high = SimpleMovingAverage()
        self._stop_high.Length = 3
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

    def _record_fill(self, subscription, fill):
        change = fill.Trade.TradeVolume if fill.Order.Side == Sides.Buy else Decimal.Negate(fill.Trade.TradeVolume)
        before = float(self._fill_position)
        signed = float(change)
        if before == 0 or before * signed > 0:
            self._entry_price = (self._entry_price * abs(before) + float(fill.Trade.TradePrice) * abs(signed)) / (abs(before) + abs(signed))
        elif abs(signed) > abs(before):
            self._entry_price = float(fill.Trade.TradePrice)
        self._fill_position = Decimal.Add(self._fill_position, change)
        if self._fill_position == 0:
            self._entry_price = 0.0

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
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        squeezeMean = self._candle_value(self._squeezeMean, candle)
        squeezeDeviation = self._candle_value(self._squeezeDeviation, candle)
        kc = self._candle_value(self._kc, candle)
        kcAtr = self._candle_value(self._kcAtr, candle)
        atr = self._candle_value(self._atr, candle)
        bull = bear = 0.0
        if self._mean.IsFormed:
            up = float(candle.ClosePrice) - mean - deviation * self.BbMultiplier
            down = mean - deviation * self.BbMultiplier - float(candle.ClosePrice)
            up_positive = self._number_value(self._bull_positive, max(0.0, up), candle.OpenTime)
            up_total = self._number_value(self._bull_total, abs(up), candle.OpenTime)
            down_positive = self._number_value(self._bear_positive, max(0.0, down), candle.OpenTime)
            down_total = self._number_value(self._bear_total, abs(down), candle.OpenTime)
            bull = 0.0 if up_total == 0 else 100.0 * up_positive / up_total
            bear = 0.0 if down_total == 0 else 100.0 * down_positive / down_total
        stop_low = self._number_value(self._stop_low, float(candle.ClosePrice) - atr * self.AtrMultiplier, candle.OpenTime) if self._atr.IsFormed else 0.0
        stop_high = self._number_value(self._stop_high, float(candle.ClosePrice) + atr * self.AtrMultiplier, candle.OpenTime) if self._atr.IsFormed else 0.0
        previous_bull, previous_bear = self._previous_bull, self._previous_bear
        self._previous_bull = bull if self._bull_positive.IsFormed else None
        self._previous_bear = bear if self._bear_positive.IsFormed else None
        if not self._mean.IsFormed or not self._deviation.IsFormed or not self._squeezeMean.IsFormed or not self._squeezeDeviation.IsFormed or not self._kc.IsFormed or not self._kcAtr.IsFormed or not self._atr.IsFormed:
            return
        if previous_bull is None or previous_bear is None or not self._stop_low.IsFormed:
            return
        squeeze_off = squeezeMean + squeezeDeviation * self.SqueezeBbMultiplier > kc + kcAtr * self.KcMultiplier or squeezeMean - squeezeDeviation * self.SqueezeBbMultiplier < kc - kcAtr * self.KcMultiplier
        is_buy = squeeze_off and previous_bull <= self.Threshold and bull > self.Threshold
        is_sell = squeeze_off and previous_bear <= self.Threshold and bear > self.Threshold
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        target = None
        if self.Position > 0 and (price <= self._entry_stop or price >= self._entry_price + abs(self._entry_price - self._entry_stop) * self.RrRatio):
            target = Decimal.Zero
        if self.Position < 0 and (price >= self._entry_stop or price <= self._entry_price - abs(self._entry_price - self._entry_stop) * self.RrRatio):
            target = Decimal.Zero
        if self.Position == 0:
            if is_buy and self.Position <= 0:
                target = self.Volume
            elif is_sell and self.Position >= 0:
                target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._entry_stop = stop_low if target > 0 else stop_high

    def CreateClone(self):
        return bb_breakout_momentum_squeeze_strategy()
