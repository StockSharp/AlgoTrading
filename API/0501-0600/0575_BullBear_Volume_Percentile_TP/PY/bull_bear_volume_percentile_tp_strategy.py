import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy
from System.Collections.Generic import List as ClrList, Queue as ClrQueue
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, StandardDeviation, SimpleMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class bull_bear_volume_percentile_tp_strategy(Strategy):
    """Trades normalized Bull/Bear power crossings with frozen ATR targets adjusted by inclusive volume and price ranks."""

    def __init__(self):
        super(bull_bear_volume_percentile_tp_strategy, self).__init__()
        self._settings = {}
        self._settings["EmaLength"] = self.Param("EmaLength", 21).SetDisplay("EmaLength", "Close EMA length for Bull/Bear power.", "Parameters")
        self._settings["ZLength"] = self.Param("ZLength", 252).SetDisplay("ZLength", "Population power mean and deviation window.", "Parameters")
        self._settings["ZThreshold"] = self.Param("ZThreshold", Decimal.Parse("1.618")).SetDisplay("ZThreshold", "Strict positive and negative Z-score crossing threshold.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 20).SetDisplay("AtrLength", "Wilder ATR length used to freeze target distances.", "Parameters")
        self._settings["VolumeLength"] = self.Param("VolumeLength", 100).SetDisplay("VolumeLength", "Current-inclusive volume mean length.", "Parameters")
        self._settings["PercentileLength"] = self.Param("PercentileLength", 100).SetDisplay("PercentileLength", "Current-inclusive price and volume rank window.", "Parameters")
        self._settings["Target1"] = self.Param("Target1", Decimal.Parse("1.618")).SetDisplay("Target1", "First cumulative one-third target ATR multiplier.", "Parameters")
        self._settings["Target2"] = self.Param("Target2", Decimal.Parse("2.382")).SetDisplay("Target2", "Second cumulative two-thirds target ATR multiplier.", "Parameters")
        self._settings["Target3"] = self.Param("Target3", Decimal.Parse("3.618")).SetDisplay("Target3", "Final full-close target ATR multiplier.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source interval; manual profit exits use bar closes.", "Parameters")
        self._ema = self._atr = self._power_deviation = None
        self._power_average = self._volume_average = None
        self._volume_rank_order = self._volume_rank_sorted = None
        self._price_rank_order = self._price_rank_sorted = None
        self._last_time = DateTime.MinValue
        self._previous_z = None
        self._planned_distances = []
        self._distances = []
        self._entry_price = self._entry_volume = self._filled_position = Decimal.Zero
        self._stage = 0
        self._pending = None
        self.OrderRegistering += self._remember_order
        self.OwnTradeReceived += self._on_fill

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def ZLength(self):
        return self._settings["ZLength"].Value

    @ZLength.setter
    def ZLength(self, value):
        self._settings["ZLength"].Value = value

    @property
    def ZThreshold(self):
        return self._settings["ZThreshold"].Value

    @ZThreshold.setter
    def ZThreshold(self, value):
        self._settings["ZThreshold"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def VolumeLength(self):
        return self._settings["VolumeLength"].Value

    @VolumeLength.setter
    def VolumeLength(self, value):
        self._settings["VolumeLength"].Value = value

    @property
    def PercentileLength(self):
        return self._settings["PercentileLength"].Value

    @PercentileLength.setter
    def PercentileLength(self, value):
        self._settings["PercentileLength"].Value = value

    @property
    def Target1(self):
        return self._settings["Target1"].Value

    @Target1.setter
    def Target1(self, value):
        self._settings["Target1"].Value = value

    @property
    def Target2(self):
        return self._settings["Target2"].Value

    @Target2.setter
    def Target2(self, value):
        self._settings["Target2"].Value = value

    @property
    def Target3(self):
        return self._settings["Target3"].Value

    @Target3.setter
    def Target3(self, value):
        self._settings["Target3"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def _on_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position):
            self._entry_price = trade.Trade.TradePrice
            self._entry_volume = abs(current)
            self._distances = list(self._planned_distances)
            self._stage = 0
        elif abs(current) > abs(self._filled_position):
            self._entry_price = (self._entry_price * abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / abs(current)
            self._entry_volume = abs(current)
        self._filled_position = current

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bull_bear_volume_percentile_tp_strategy, self).OnReseted()
        self._ema = self._atr = self._power_deviation = None
        self._power_average = self._volume_average = None
        self._volume_rank_order = self._volume_rank_sorted = None
        self._price_rank_order = self._price_rank_sorted = None
        self._last_time = DateTime.MinValue
        self._previous_z = None
        self._planned_distances = []
        self._distances = []
        self._entry_price = self._entry_volume = self._filled_position = Decimal.Zero
        self._stage = 0
        self._pending = None

    def OnStarted2(self, time):
        if self.EmaLength < 1 or self.ZLength < 2 or self.ZThreshold <= 0 or self.AtrLength < 1 or self.VolumeLength < 1 or self.PercentileLength < 1:
            raise InvalidOperationException("Positive indicator windows and threshold are required.")
        if not 0 < self.Target1 < self.Target2 < self.Target3:
            raise InvalidOperationException("Three increasing positive target multipliers are required.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise InvalidOperationException("A positive source interval is required.")
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        self._power_deviation = StandardDeviation()
        self._power_deviation.Length = self.ZLength
        self._power_average = SimpleMovingAverage()
        self._power_average.Length = self.ZLength
        self._volume_average = SimpleMovingAverage()
        self._volume_average.Length = self.VolumeLength
        self._volume_rank_order, self._volume_rank_sorted = ClrQueue[Decimal](), ClrList[Decimal]()
        self._price_rank_order, self._price_rank_sorted = ClrQueue[Decimal](), ClrList[Decimal]()
        super(bull_bear_volume_percentile_tp_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawIndicator(area, self._ema)
            self.DrawOwnTrades(area)

    def _value(self, indicator, value, time):
        sample = DecimalIndicatorValue(indicator, value, time)
        sample.IsFinal = True
        return indicator.Process(sample)

    def _rank(self, order, values, value):
        if order.Count == self.PercentileLength:
            values.Remove(order.Dequeue())
        low, high = 0, values.Count
        while low < high:
            middle = low + (high - low) // 2
            if values[middle] <= value:
                low = middle + 1
            else:
                high = middle
        values.Insert(low, value)
        order.Enqueue(value)
        return Decimal(low + 1) / Decimal(self.PercentileLength) if order.Count == self.PercentileLength else None

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        ema = self._value(self._ema, candle.ClosePrice, candle.OpenTime)
        range_value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        distance = range_value.GetValue[Decimal](None) if self._atr.IsFormed else None
        volume_mean = self._value(self._volume_average, candle.TotalVolume, candle.OpenTime)
        volume_rank = self._rank(self._volume_rank_order, self._volume_rank_sorted, candle.TotalVolume)
        price_rank = self._rank(self._price_rank_order, self._price_rank_sorted, candle.ClosePrice)
        z = None
        if self._ema.IsFormed:
            power = candle.HighPrice + candle.LowPrice - Decimal(2) * ema.GetValue[Decimal](None)
            mean = self._value(self._power_average, power, candle.OpenTime)
            sd = self._value(self._power_deviation, power, candle.OpenTime)
            if self._power_average.IsFormed and self._power_deviation.IsFormed and sd.GetValue[Decimal](None) > 0:
                z = (power - mean.GetValue[Decimal](None)) / sd.GetValue[Decimal](None)
        before = self._previous_z
        self._previous_z = z
        if not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        direction = 0
        if before is not None and z is not None:
            direction = 1 if before <= self.ZThreshold and z > self.ZThreshold else -1 if before >= -self.ZThreshold and z < -self.ZThreshold else 0
        if direction and distance is not None and distance > 0 and self._volume_average.IsFormed and volume_mean.GetValue[Decimal](None) > 0 and volume_rank is not None and price_rank is not None:
            factor = candle.TotalVolume / volume_mean.GetValue[Decimal](None) * (Decimal.Parse("0.5") + volume_rank) * (Decimal.Parse("0.5") + (Decimal.One - price_rank if direction > 0 else price_rank))
            if factor > 0:
                self._planned_distances = [self.Target1 * distance * factor, self.Target2 * distance * factor, self.Target3 * distance * factor]
                self._move_to(Decimal(direction) * self.Volume)
                return
        if self.Position > 0 and before is not None and before >= 0 and z is not None and z < 0 or self.Position < 0 and before is not None and before <= 0 and z is not None and z > 0:
            self._move_to(Decimal.Zero)
            return
        if self.Position == 0 or len(self._distances) != 3:
            return
        gain = (candle.ClosePrice - self._entry_price) * Decimal(Math.Sign(self.Position))
        reached = sum(1 for target in self._distances if gain >= target)
        if reached <= self._stage:
            return
        step = self.Security.VolumeStep
        if step is None:
            step = Decimal.One
        remaining = Decimal.Floor(self._entry_volume * Decimal(3 - reached) / Decimal(3) / step) * step
        if remaining < abs(self.Position):
            self._stage = reached
            self._move_to(Decimal(Math.Sign(self.Position)) * remaining)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bull_bear_volume_percentile_tp_strategy()
