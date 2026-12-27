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


class enhanced_market_structure_strategy(Strategy):
    def __init__(self):
        super(enhanced_market_structure_strategy, self).__init__()
        self._pSwingLength = self.Param("SwingLength", 10).SetDisplay("Swing Length", "Swing Length", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pRsiPeriod = self.Param("RsiPeriod", 14).SetDisplay("Rsi Period", "Rsi Period", "Strategy")
        self._pFastEmaPeriod = self.Param("FastEmaPeriod", 12).SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy")
        self._pSlowEmaPeriod = self.Param("SlowEmaPeriod", 26).SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy")
        self._pMacdFast = self.Param("MacdFast", 12).SetDisplay("Macd Fast", "Macd Fast", "Strategy")
        self._pMacdSlow = self.Param("MacdSlow", 26).SetDisplay("Macd Slow", "Macd Slow", "Strategy")
        self._pMacdSignal = self.Param("MacdSignal", 9).SetDisplay("Macd Signal", "Macd Signal", "Strategy")
        self._pVolumePeriod = self.Param("VolumePeriod", 20).SetDisplay("Volume Period", "Volume Period", "Strategy")
        self._pMinimumAtrRatio = self.Param("MinimumAtrRatio", 0.5).SetDisplay("Minimum Atr Ratio", "Minimum Atr Ratio", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._reset_state()

    @property
    def SwingLength(self):
        return self._pSwingLength.Value

    @SwingLength.setter
    def SwingLength(self, value):
        self._pSwingLength.Value = value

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
    def MacdFast(self):
        return self._pMacdFast.Value

    @MacdFast.setter
    def MacdFast(self, value):
        self._pMacdFast.Value = value

    @property
    def MacdSlow(self):
        return self._pMacdSlow.Value

    @MacdSlow.setter
    def MacdSlow(self, value):
        self._pMacdSlow.Value = value

    @property
    def MacdSignal(self):
        return self._pMacdSignal.Value

    @MacdSignal.setter
    def MacdSignal(self, value):
        self._pMacdSignal.Value = value

    @property
    def VolumePeriod(self):
        return self._pVolumePeriod.Value

    @VolumePeriod.setter
    def VolumePeriod(self, value):
        self._pVolumePeriod.Value = value

    @property
    def MinimumAtrRatio(self):
        return float(self._pMinimumAtrRatio.Value)

    @MinimumAtrRatio.setter
    def MinimumAtrRatio(self, value):
        self._pMinimumAtrRatio.Value = value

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
        super(enhanced_market_structure_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(enhanced_market_structure_strategy, self).OnStarted2(time)
        self._reset_state()
        self._capacity = max(8, max(self.SwingLength, self.AtrPeriod, self.RsiPeriod, self.FastEmaPeriod, self.SlowEmaPeriod, self.MacdFast, self.MacdSlow, self.MacdSignal, self.VolumePeriod)*3+8)
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaPeriod
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._macdFast = ExponentialMovingAverage()
        self._macdFast.Length = self.MacdFast
        self._macdSlow = ExponentialMovingAverage()
        self._macdSlow.Length = self.MacdSlow
        self._macdSignal = ExponentialMovingAverage()
        self._macdSignal.Length = self.MacdSignal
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
            self._plot(self.CreateChartArea(), self._rsi)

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
        atr = self._candle_value(self._atr, candle)
        macd_fast = self._candle_value(self._macdFast, candle)
        macd_slow = self._candle_value(self._macdSlow, candle)
        signal = self._number_value(self._macdSignal, macd_fast-macd_slow, candle.OpenTime) if self._macdFast.IsFormed and self._macdSlow.IsFormed else 0
        volume = self._number_value(self._volume, candle.TotalVolume, candle.OpenTime)
        if not all(x.IsFormed for x in (self._fast, self._slow, self._rsi, self._atr, self._macdSignal, self._volume)) or len(self._bars) <= self.SwingLength or not self._can_trade:
            return
        previous = self._bars[-self.SwingLength-1:-1]
        high, low = max(float(b.HighPrice) for b in previous), min(float(b.LowPrice) for b in previous)
        close, opening, top, bottom = map(float, (candle.ClosePrice, candle.OpenPrice, candle.HighPrice, candle.LowPrice))
        bullish = close > high or bottom < low and close > low and close > opening
        bearish = close < low or top > high and close < high and close < opening
        liquid = float(candle.TotalVolume) > volume and top-bottom >= self.MinimumAtrRatio * atr
        if liquid and bullish and fast > slow and rsi > 50 and macd_fast-macd_slow > signal:
            self._apply_target(self.Volume)
        elif liquid and bearish and fast < slow and rsi < 50 and macd_fast-macd_slow < signal:
            self._apply_target(Decimal.Negate(self.Volume))

    def CreateClone(self):
        return enhanced_market_structure_strategy()
