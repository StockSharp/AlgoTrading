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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, SimpleMovingAverage, StandardDeviation
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class energy_advanced_policy_strategy(Strategy):
    def __init__(self):
        super(energy_advanced_policy_strategy, self).__init__()
        self._pFastLength = self.Param("FastLength", 21).SetDisplay("Fast Length", "Fast Length", "Strategy")
        self._pSlowLength = self.Param("SlowLength", 55).SetDisplay("Slow Length", "Slow Length", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pRsiOverbought = self.Param("RsiOverbought", 70.0).SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy")
        self._pBbLength = self.Param("BbLength", 20).SetDisplay("Bb Length", "Bb Length", "Strategy")
        self._pBbMult = self.Param("BbMult", 2.0).SetDisplay("Bb Mult", "Bb Mult", "Strategy")
        self._pBbSqueezePercent = self.Param("BbSqueezePercent", 1.0).SetDisplay("Bb Squeeze Percent", "Bb Squeeze Percent", "Strategy")
        self._pNewsSentiment = self.Param("NewsSentiment", 0.0).SetDisplay("News Sentiment", "News Sentiment", "Strategy")
        self._pIsNewsFilterEnabled = self.Param("IsNewsFilterEnabled", False).SetDisplay("Is News Filter Enabled", "Is News Filter Enabled", "Strategy")
        self._pIsPolicyDetectionEnabled = self.Param("IsPolicyDetectionEnabled", False).SetDisplay("Is Policy Detection Enabled", "Is Policy Detection Enabled", "Strategy")
        self._pPolicyVolumeThreshold = self.Param("PolicyVolumeThreshold", 2.0).SetDisplay("Policy Volume Threshold", "Policy Volume Threshold", "Strategy")
        self._pPolicyPriceThreshold = self.Param("PolicyPriceThreshold", 1.0).SetDisplay("Policy Price Threshold", "Policy Price Threshold", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def FastLength(self):
        return self._pFastLength.Value

    @FastLength.setter
    def FastLength(self, value):
        self._pFastLength.Value = value

    @property
    def SlowLength(self):
        return self._pSlowLength.Value

    @SlowLength.setter
    def SlowLength(self, value):
        self._pSlowLength.Value = value

    @property
    def RsiLength(self):
        return self._pRsiLength.Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def RsiOverbought(self):
        return float(self._pRsiOverbought.Value)

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._pRsiOverbought.Value = value

    @property
    def BbLength(self):
        return self._pBbLength.Value

    @BbLength.setter
    def BbLength(self, value):
        self._pBbLength.Value = value

    @property
    def BbMult(self):
        return float(self._pBbMult.Value)

    @BbMult.setter
    def BbMult(self, value):
        self._pBbMult.Value = value

    @property
    def BbSqueezePercent(self):
        return float(self._pBbSqueezePercent.Value)

    @BbSqueezePercent.setter
    def BbSqueezePercent(self, value):
        self._pBbSqueezePercent.Value = value

    @property
    def NewsSentiment(self):
        return float(self._pNewsSentiment.Value)

    @NewsSentiment.setter
    def NewsSentiment(self, value):
        self._pNewsSentiment.Value = value

    @property
    def IsNewsFilterEnabled(self):
        return self._pIsNewsFilterEnabled.Value

    @IsNewsFilterEnabled.setter
    def IsNewsFilterEnabled(self, value):
        self._pIsNewsFilterEnabled.Value = value

    @property
    def IsPolicyDetectionEnabled(self):
        return self._pIsPolicyDetectionEnabled.Value

    @IsPolicyDetectionEnabled.setter
    def IsPolicyDetectionEnabled(self, value):
        self._pIsPolicyDetectionEnabled.Value = value

    @property
    def PolicyVolumeThreshold(self):
        return float(self._pPolicyVolumeThreshold.Value)

    @PolicyVolumeThreshold.setter
    def PolicyVolumeThreshold(self, value):
        self._pPolicyVolumeThreshold.Value = value

    @property
    def PolicyPriceThreshold(self):
        return float(self._pPolicyPriceThreshold.Value)

    @PolicyPriceThreshold.setter
    def PolicyPriceThreshold(self, value):
        self._pPolicyPriceThreshold.Value = value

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
        super(energy_advanced_policy_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(energy_advanced_policy_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.FastLength, self.SlowLength, self.RsiLength, self.BbLength)*3+8)
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastLength
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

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
        fast = self._candle_value(self._fast, candle)
        slow = self._candle_value(self._slow, candle)
        rsi = self._candle_value(self._rsi, candle)
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        average_volume = sum(float(b.TotalVolume) for b in self._bars[-self.BbLength-1:-1])/self.BbLength if len(self._bars) > self.BbLength else 0
        if not all(x.IsFormed for x in (self._fast, self._slow, self._rsi, self._mean, self._deviation)) or len(self._bars) <= self.BbLength:
            return
        previous = float(self._bars[-2].ClosePrice)
        sentiment = self.NewsSentiment
        if self.IsPolicyDetectionEnabled and previous > 0 and float(candle.TotalVolume) > average_volume * self.PolicyVolumeThreshold:
            change = 100 * (float(candle.ClosePrice) / previous - 1)
            if abs(change) > self.PolicyPriceThreshold:
                sentiment = 1 if change > 0 else -1
        if not self._can_trade:
            return
        if self.Position > 0 and (rsi > self.RsiOverbought or fast <= slow):
            self._apply_target(0)
        elif self.Position == 0 and fast > slow and rsi < self.RsiOverbought and mean > 0 and 200 * self.BbMult * deviation / mean > self.BbSqueezePercent and (not self.IsNewsFilterEnabled or sentiment > 0):
            self._apply_target(self.Volume)

    def CreateClone(self):
        return energy_advanced_policy_strategy()
