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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, StandardDeviation
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class entry_fragger_strategy(Strategy):
    def __init__(self):
        super(entry_fragger_strategy, self).__init__()
        self._pBuySignalAccuracy = self.Param("BuySignalAccuracy", 2).SetDisplay("Buy Signal Accuracy", "Buy Signal Accuracy", "Strategy")
        self._pSellSignalAccuracy = self.Param("SellSignalAccuracy", 2).SetDisplay("Sell Signal Accuracy", "Sell Signal Accuracy", "Strategy")
        self._pEmaPeriod = self.Param("EmaPeriod", 50).SetDisplay("Ema Period", "Ema Period", "Strategy")
        self._pDeviationPeriod = self.Param("DeviationPeriod", 20).SetDisplay("Deviation Period", "Deviation Period", "Strategy")
        self._pIsReverseEnabled = self.Param("IsReverseEnabled", True).SetDisplay("Is Reverse Enabled", "Is Reverse Enabled", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def BuySignalAccuracy(self):
        return self._pBuySignalAccuracy.Value

    @BuySignalAccuracy.setter
    def BuySignalAccuracy(self, value):
        self._pBuySignalAccuracy.Value = value

    @property
    def SellSignalAccuracy(self):
        return self._pSellSignalAccuracy.Value

    @SellSignalAccuracy.setter
    def SellSignalAccuracy(self, value):
        self._pSellSignalAccuracy.Value = value

    @property
    def EmaPeriod(self):
        return self._pEmaPeriod.Value

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._pEmaPeriod.Value = value

    @property
    def DeviationPeriod(self):
        return self._pDeviationPeriod.Value

    @DeviationPeriod.setter
    def DeviationPeriod(self, value):
        self._pDeviationPeriod.Value = value

    @property
    def IsReverseEnabled(self):
        return self._pIsReverseEnabled.Value

    @IsReverseEnabled.setter
    def IsReverseEnabled(self, value):
        self._pIsReverseEnabled.Value = value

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
        self._red_count = 0
        self._green_count = 0
        self._previous_ema = None

    def OnReseted(self):
        super(entry_fragger_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(entry_fragger_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.BuySignalAccuracy, self.SellSignalAccuracy, self.EmaPeriod, self.DeviationPeriod)*3+8)
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.DeviationPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)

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
        ema = self._candle_value(self._ema, candle)
        deviation = self._candle_value(self._deviation, candle)
        previous_ema = self._previous_ema
        if self._ema.IsFormed:
            self._previous_ema = ema
        red, green = self._red_count, self._green_count
        self._red_count = red+1 if candle.ClosePrice < candle.OpenPrice else 0
        self._green_count = green+1 if candle.ClosePrice > candle.OpenPrice else 0
        if not self._ema.IsFormed or not self._deviation.IsFormed or previous_ema is None or len(self._bars) < 2 or not self._can_trade:
            return
        cloud = ema+deviation/4
        previous = self._bars[-2]
        close = float(candle.ClosePrice)
        side = 1 if red >= self.BuySignalAccuracy and float(previous.ClosePrice) < previous_ema and candle.ClosePrice > candle.OpenPrice and close > cloud else -1 if green >= self.SellSignalAccuracy and previous.ClosePrice > previous.OpenPrice and candle.ClosePrice < candle.OpenPrice and close > cloud else 0
        if side == 0:
            return
        target = self.Volume if side > 0 else Decimal.Negate(self.Volume)
        if not self.IsReverseEnabled and self.Position != 0 and (self.Position > 0) != (side > 0):
            target = Decimal.Zero
        self._apply_target(target)

    def CreateClone(self):
        return entry_fragger_strategy()
