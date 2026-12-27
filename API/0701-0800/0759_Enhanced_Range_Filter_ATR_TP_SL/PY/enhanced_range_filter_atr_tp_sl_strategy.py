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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, AverageTrueRange, SimpleMovingAverage
from StockSharp.Algo.Strategies import Strategy
from indicator_extensions import process_candle, process_float, to_decimal


class enhanced_range_filter_atr_tp_sl_strategy(Strategy):
    def __init__(self):
        super(enhanced_range_filter_atr_tp_sl_strategy, self).__init__()
        self._pRangePeriod = self.Param("RangePeriod", 20).SetDisplay("Range Period", "Range Period", "Strategy")
        self._pRangeMultiplier = self.Param("RangeMultiplier", 2.0).SetDisplay("Range Multiplier", "Range Multiplier", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pRsiLower = self.Param("RsiLower", 40.0).SetDisplay("Rsi Lower", "Rsi Lower", "Strategy")
        self._pRsiUpper = self.Param("RsiUpper", 60.0).SetDisplay("Rsi Upper", "Rsi Upper", "Strategy")
        self._pFastEmaPeriod = self.Param("FastEmaPeriod", 9).SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy")
        self._pSlowEmaPeriod = self.Param("SlowEmaPeriod", 21).SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy")
        self._pVolumePeriod = self.Param("VolumePeriod", 20).SetDisplay("Volume Period", "Volume Period", "Strategy")
        self._pAtrAveragePeriod = self.Param("AtrAveragePeriod", 20).SetDisplay("Atr Average Period", "Atr Average Period", "Strategy")
        self._pMinimumAtrRatio = self.Param("MinimumAtrRatio", 1.0).SetDisplay("Minimum Atr Ratio", "Minimum Atr Ratio", "Strategy")
        self._pTakeProfitMultiplier = self.Param("TakeProfitMultiplier", 3.0).SetDisplay("Take Profit Multiplier", "Take Profit Multiplier", "Strategy")
        self._pStopLossMultiplier = self.Param("StopLossMultiplier", 1.5).SetDisplay("Stop Loss Multiplier", "Stop Loss Multiplier", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()
        self.OwnTradeReceived += self._on_fill

    @property
    def RangePeriod(self):
        return self._pRangePeriod.Value

    @RangePeriod.setter
    def RangePeriod(self, value):
        self._pRangePeriod.Value = value

    @property
    def RangeMultiplier(self):
        return float(self._pRangeMultiplier.Value)

    @RangeMultiplier.setter
    def RangeMultiplier(self, value):
        self._pRangeMultiplier.Value = value

    @property
    def AtrPeriod(self):
        return self._pAtrPeriod.Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

    @property
    def RsiPeriod(self):
        return self._pRsiPeriod.Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._pRsiPeriod.Value = value

    @property
    def RsiLower(self):
        return float(self._pRsiLower.Value)

    @RsiLower.setter
    def RsiLower(self, value):
        self._pRsiLower.Value = value

    @property
    def RsiUpper(self):
        return float(self._pRsiUpper.Value)

    @RsiUpper.setter
    def RsiUpper(self, value):
        self._pRsiUpper.Value = value

    @property
    def FastEmaPeriod(self):
        return self._pFastEmaPeriod.Value

    @FastEmaPeriod.setter
    def FastEmaPeriod(self, value):
        self._pFastEmaPeriod.Value = value

    @property
    def SlowEmaPeriod(self):
        return self._pSlowEmaPeriod.Value

    @SlowEmaPeriod.setter
    def SlowEmaPeriod(self, value):
        self._pSlowEmaPeriod.Value = value

    @property
    def VolumePeriod(self):
        return self._pVolumePeriod.Value

    @VolumePeriod.setter
    def VolumePeriod(self, value):
        self._pVolumePeriod.Value = value

    @property
    def AtrAveragePeriod(self):
        return self._pAtrAveragePeriod.Value

    @AtrAveragePeriod.setter
    def AtrAveragePeriod(self, value):
        self._pAtrAveragePeriod.Value = value

    @property
    def MinimumAtrRatio(self):
        return float(self._pMinimumAtrRatio.Value)

    @MinimumAtrRatio.setter
    def MinimumAtrRatio(self, value):
        self._pMinimumAtrRatio.Value = value

    @property
    def TakeProfitMultiplier(self):
        return float(self._pTakeProfitMultiplier.Value)

    @TakeProfitMultiplier.setter
    def TakeProfitMultiplier(self, value):
        self._pTakeProfitMultiplier.Value = value

    @property
    def StopLossMultiplier(self):
        return float(self._pStopLossMultiplier.Value)

    @StopLossMultiplier.setter
    def StopLossMultiplier(self, value):
        self._pStopLossMultiplier.Value = value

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
        self._entry_price = 0.0
        self._filled_position = 0.0
        self._filter = None
        self._stop_distance = 0.0
        self._take_distance = 0.0
        self._stop_price = 0.0
        self._take_price = 0.0

    def OnReseted(self):
        super(enhanced_range_filter_atr_tp_sl_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(enhanced_range_filter_atr_tp_sl_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.RangePeriod, self.AtrPeriod, self.RsiPeriod, self.FastEmaPeriod, self.SlowEmaPeriod, self.VolumePeriod, self.AtrAveragePeriod)*3+8)
        self._range = ExponentialMovingAverage()
        self._range.Length = self.RangePeriod
        self._smoothRange = ExponentialMovingAverage()
        self._smoothRange.Length = self.RangePeriod * 2 - 1
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._atrAverage = SimpleMovingAverage()
        self._atrAverage.Length = self.AtrAveragePeriod
        self._volume = SimpleMovingAverage()
        self._volume.Length = self.VolumePeriod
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

    def _on_fill(self, strategy, trade):
        position = float(self.Position)
        if position == 0:
            self._entry_price = 0.0
        elif self._filled_position == 0 or (position > 0) != (self._filled_position > 0):
            self._entry_price = float(trade.Trade.TradePrice)
        elif abs(position) > abs(self._filled_position):
            self._entry_price = (self._entry_price*abs(self._filled_position)+float(trade.Trade.TradePrice)*float(trade.Trade.TradeVolume))/abs(position)
        self._filled_position = position
        if position != 0:
            side = 1 if position > 0 else -1
            self._stop_price = self._entry_price-side*self._stop_distance
            self._take_price = self._entry_price+side*self._take_distance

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
        atr = self._candle_value(self._atr, candle)
        atr_average = self._number_value(self._atrAverage, atr, candle.OpenTime) if self._atr.IsFormed else 0
        volume = self._number_value(self._volume, candle.TotalVolume, candle.OpenTime)
        if len(self._bars) < 2:
            return
        price = float(candle.ClosePrice)
        change = abs(price-float(self._bars[-2].ClosePrice))
        range_value = self._number_value(self._range, change, candle.OpenTime)
        smooth = self._number_value(self._smoothRange, range_value, candle.OpenTime) if self._range.IsFormed else 0
        if not self._smoothRange.IsFormed:
            return
        previous = price if self._filter is None else self._filter
        self._filter = max(previous, price-self.RangeMultiplier*smooth) if price > previous else min(previous, price+self.RangeMultiplier*smooth)
        if not all(x.IsFormed for x in (self._fast, self._slow, self._rsi, self._atr, self._atrAverage, self._volume)) or not self._can_trade:
            return
        if self.Position != 0:
            if (price <= self._stop_price or price >= self._take_price) if self.Position > 0 else (price >= self._stop_price or price <= self._take_price):
                self._apply_target(0)
            return
        valid = float(candle.TotalVolume) > volume and self.RsiLower <= rsi <= self.RsiUpper and atr > self.MinimumAtrRatio*atr_average
        side = 1 if valid and float(self._bars[-2].ClosePrice) <= previous and price > self._filter and fast > slow else -1 if valid and float(self._bars[-2].ClosePrice) >= previous and price < self._filter and fast < slow else 0
        if side == 0:
            return
        self._stop_distance = atr*self.StopLossMultiplier
        self._take_distance = atr*self.TakeProfitMultiplier
        self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))

    def CreateClone(self):
        return enhanced_range_filter_atr_tp_sl_strategy()
