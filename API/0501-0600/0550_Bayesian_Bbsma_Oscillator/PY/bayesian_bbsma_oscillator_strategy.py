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


class bayesian_bbsma_oscillator_strategy(Strategy):
    def __init__(self):
        super(bayesian_bbsma_oscillator_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBbSmaPeriod = self.Param("BbSmaPeriod", 20).SetDisplay("Bb Sma Period", "Bb Sma Period", "Strategy")
        self._pBbStdDevMult = self.Param("BbStdDevMult", 2.5).SetDisplay("Bb Std Dev Mult", "Bb Std Dev Mult", "Strategy")
        self._pAoFast = self.Param("AoFast", 5).SetDisplay("Ao Fast", "Ao Fast", "Strategy")
        self._pAoSlow = self.Param("AoSlow", 34).SetDisplay("Ao Slow", "Ao Slow", "Strategy")
        self._pAcFast = self.Param("AcFast", 5).SetDisplay("Ac Fast", "Ac Fast", "Strategy")
        self._pSmaPeriod = self.Param("SmaPeriod", 20).SetDisplay("Sma Period", "Sma Period", "Strategy")
        self._pBayesPeriod = self.Param("BayesPeriod", 20).SetDisplay("Bayes Period", "Bayes Period", "Strategy")
        self._pLowerThreshold = self.Param("LowerThreshold", 15.0).SetDisplay("Lower Threshold", "Lower Threshold", "Strategy")
        self._pJawLength = self.Param("JawLength", 13).SetDisplay("Jaw Length", "Jaw Length", "Strategy")
        self._pIsBwConfirmationEnabled = self.Param("IsBwConfirmationEnabled", False).SetDisplay("Is Bw Confirmation Enabled", "Is Bw Confirmation Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BbSmaPeriod(self):
        return int(self._pBbSmaPeriod.Value)

    @BbSmaPeriod.setter
    def BbSmaPeriod(self, value):
        self._pBbSmaPeriod.Value = value

    @property
    def BbStdDevMult(self):
        return float(self._pBbStdDevMult.Value)

    @BbStdDevMult.setter
    def BbStdDevMult(self, value):
        self._pBbStdDevMult.Value = value

    @property
    def AoFast(self):
        return int(self._pAoFast.Value)

    @AoFast.setter
    def AoFast(self, value):
        self._pAoFast.Value = value

    @property
    def AoSlow(self):
        return int(self._pAoSlow.Value)

    @AoSlow.setter
    def AoSlow(self, value):
        self._pAoSlow.Value = value

    @property
    def AcFast(self):
        return int(self._pAcFast.Value)

    @AcFast.setter
    def AcFast(self, value):
        self._pAcFast.Value = value

    @property
    def SmaPeriod(self):
        return int(self._pSmaPeriod.Value)

    @SmaPeriod.setter
    def SmaPeriod(self, value):
        self._pSmaPeriod.Value = value

    @property
    def BayesPeriod(self):
        return int(self._pBayesPeriod.Value)

    @BayesPeriod.setter
    def BayesPeriod(self, value):
        self._pBayesPeriod.Value = value

    @property
    def LowerThreshold(self):
        return float(self._pLowerThreshold.Value)

    @LowerThreshold.setter
    def LowerThreshold(self, value):
        self._pLowerThreshold.Value = value

    @property
    def JawLength(self):
        return int(self._pJawLength.Value)

    @JawLength.setter
    def JawLength(self, value):
        self._pJawLength.Value = value

    @property
    def IsBwConfirmationEnabled(self):
        return self._pIsBwConfirmationEnabled.Value

    @IsBwConfirmationEnabled.setter
    def IsBwConfirmationEnabled(self, value):
        self._pIsBwConfirmationEnabled.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._conditions = []
        self._jaw_values = []
        self._previous_ao = self._previous_ac = None
        self._previous_up = self._previous_down = self._previous_prime = None

    def OnReseted(self):
        super(bayesian_bbsma_oscillator_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(bayesian_bbsma_oscillator_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.BbSmaPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BbSmaPeriod
        self._sma = SimpleMovingAverage()
        self._sma.Length = self.SmaPeriod
        self._aoFast = SimpleMovingAverage()
        self._aoFast.Length = self.AoFast
        self._aoSlow = SimpleMovingAverage()
        self._aoSlow.Length = self.AoSlow
        self._jaw = SmoothedMovingAverage()
        self._jaw.Length = self.JawLength
        self._ac_mean = SimpleMovingAverage()
        self._ac_mean.Length = self.AcFast
        if self.BayesPeriod < 1 or not 0.0 < self.LowerThreshold < 100.0:
            raise InvalidOperationException("A positive probability window and a threshold between zero and 100 are required.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)
            self._plot(area, self._sma)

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
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)
        sma = self._candle_value(self._sma, candle)
        aoFast = self._number_value(self._aoFast, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        aoSlow = self._number_value(self._aoSlow, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        jaw = self._number_value(self._jaw, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        ao = aoFast - aoSlow
        ao_is_formed = self._aoFast.IsFormed and self._aoSlow.IsFormed
        ac = ao - self._number_value(self._ac_mean, ao, candle.OpenTime) if ao_is_formed else 0.0
        previous_ao, previous_ac = self._previous_ao, self._previous_ac
        if ao_is_formed:
            self._previous_ao = ao
        if self._ac_mean.IsFormed:
            self._previous_ac = ac
        if self._jaw.IsFormed:
            self._jaw_values.append(jaw)
            if len(self._jaw_values) > 9:
                self._jaw_values.pop(0)
        if not self._mean.IsFormed or not self._deviation.IsFormed or not self._sma.IsFormed:
            return
        levels = (mean + deviation * self.BbStdDevMult, mean, sma)
        self._conditions.append([1 if float(candle.ClosePrice) > level else -1 if float(candle.ClosePrice) < level else 0 for level in levels])
        if len(self._conditions) > self.BayesPeriod:
            self._conditions.pop(0)
        if len(self._conditions) < self.BayesPeriod or self.IsBwConfirmationEnabled and (previous_ao is None or previous_ac is None or len(self._jaw_values) < 9):
            return
        current = self._calculate_probability()
        if current is None:
            return
        previous_up, previous_down, previous_prime = self._previous_up, self._previous_down, self._previous_prime
        self._previous_up, self._previous_down, self._previous_prime = current
        if previous_up is None:
            return
        threshold = self.LowerThreshold / 100.0
        prime_cross = previous_prime <= threshold and current[2] > threshold
        shifted_jaw = self._jaw_values[0] if len(self._jaw_values) >= 9 else 0.0
        bull = not self.IsBwConfirmationEnabled or ao > previous_ao and ac > previous_ac and float(candle.ClosePrice) > shifted_jaw and float(candle.OpenPrice) > shifted_jaw
        bear = not self.IsBwConfirmationEnabled or ao < previous_ao and ac < previous_ac and float(candle.ClosePrice) < shifted_jaw and float(candle.OpenPrice) < shifted_jaw
        is_buy = bull and (previous_up <= threshold and current[0] > threshold or prime_cross and current[0] > current[1])
        is_sell = bear and (previous_down <= threshold and current[1] > threshold or prime_cross and current[1] > current[0])
        if not self._can_trade:
            return
        if is_buy and self.Position <= 0:
            self._apply_target(self.Volume)
        elif is_sell and self.Position >= 0:
            self._apply_target(Decimal.Negate(self.Volume))

    def _calculate_probability(self):
        above, below = [], []
        for index in range(3):
            up = sum(1 for row in self._conditions if row[index] > 0)
            down = sum(1 for row in self._conditions if row[index] < 0)
            if up + down == 0:
                return None
            above.append(up / float(up + down))
            below.append(down / float(up + down))
        def odds(values):
            numerator, opposite = 1.0, 1.0
            for value in values:
                numerator *= value
                opposite *= 1.0 - value
            return None if numerator + opposite == 0 else numerator / (numerator + opposite)
        up, down = odds(above), odds(below)
        if up is None or down is None:
            return None
        product = up * down
        divisor = product + (1.0 - up) * (1.0 - down)
        return up, down, 0.0 if divisor == 0 else product / divisor

    def CreateClone(self):
        return bayesian_bbsma_oscillator_strategy()
