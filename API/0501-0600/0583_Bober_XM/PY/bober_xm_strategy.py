import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Math, Convert, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, WeightedMovingAverage, OnBalanceVolume, SimpleMovingAverage, AverageDirectionalIndex, DecimalIndicatorValue, CandleIndicatorValue

class bober_xm_strategy(Strategy):
    """Keltner breakouts confirmed by WMA and Wilder ADX, with OBV-mean exits and percentage protection."""

    def __init__(self):
        super(bober_xm_strategy, self).__init__()
        self._settings = {}
        self._settings["EmaPeriod"] = self.Param("EmaPeriod", 20).SetDisplay("EmaPeriod", "Close EMA period for the Keltner center.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 10).SetDisplay("AtrPeriod", "Wilder ATR period for the channel width.", "Parameters")
        self._settings["KeltnerMultiplier"] = self.Param("KeltnerMultiplier", Decimal.Parse("1.5", CultureInfo.InvariantCulture)).SetDisplay("KeltnerMultiplier", "Positive ATR channel-width multiplier.", "Parameters")
        self._settings["WmaPeriod"] = self.Param("WmaPeriod", 15).SetDisplay("WmaPeriod", "Weighted close average confirmation period.", "Parameters")
        self._settings["ObvMaPeriod"] = self.Param("ObvMaPeriod", 22).SetDisplay("ObvMaPeriod", "Current-inclusive simple average period of OBV.", "Parameters")
        self._settings["AdxPeriod"] = self.Param("AdxPeriod", 60).SetDisplay("AdxPeriod", "Wilder directional index and ADX smoothing period.", "Parameters")
        self._settings["AdxThreshold"] = self.Param("AdxThreshold", Decimal.Parse("35", CultureInfo.InvariantCulture)).SetDisplay("AdxThreshold", "Exclusive minimum ADX for entries and OBV exits.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "Native actual-entry stop percentage; zero disables it.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._ema = self._atr = self._wma = self._obv = self._obv_average = self._adx = None

    @property
    def EmaPeriod(self):
        return self._settings["EmaPeriod"].Value

    @EmaPeriod.setter
    def EmaPeriod(self, value):
        self._settings["EmaPeriod"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def KeltnerMultiplier(self):
        return self._settings["KeltnerMultiplier"].Value

    @KeltnerMultiplier.setter
    def KeltnerMultiplier(self, value):
        self._settings["KeltnerMultiplier"].Value = value

    @property
    def WmaPeriod(self):
        return self._settings["WmaPeriod"].Value

    @WmaPeriod.setter
    def WmaPeriod(self, value):
        self._settings["WmaPeriod"].Value = value

    @property
    def ObvMaPeriod(self):
        return self._settings["ObvMaPeriod"].Value

    @ObvMaPeriod.setter
    def ObvMaPeriod(self, value):
        self._settings["ObvMaPeriod"].Value = value

    @property
    def AdxPeriod(self):
        return self._settings["AdxPeriod"].Value

    @AdxPeriod.setter
    def AdxPeriod(self, value):
        self._settings["AdxPeriod"].Value = value

    @property
    def AdxThreshold(self):
        return self._settings["AdxThreshold"].Value

    @AdxThreshold.setter
    def AdxThreshold(self, value):
        self._settings["AdxThreshold"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(bober_xm_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._ema = self._atr = self._wma = self._obv = self._obv_average = self._adx = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.EmaPeriod, self.AtrPeriod, self.WmaPeriod, self.ObvMaPeriod, self.AdxPeriod) < 1 or self.KeltnerMultiplier <= 0 or not 0 <= self.AdxThreshold <= 100 or self.StopLossPercent < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        self._wma = WeightedMovingAverage()
        self._wma.Length = self.WmaPeriod
        self._obv = OnBalanceVolume()
        self._obv_average = SimpleMovingAverage()
        self._obv_average.Length = self.ObvMaPeriod
        self._adx = AverageDirectionalIndex()
        self._adx.Length = self.AdxPeriod
        super(bober_xm_strategy, self).OnStarted2(time)
        self.StartProtection(Unit(), Unit(self.StopLossPercent, UnitTypes.Percent) if self.StopLossPercent > 0 else Unit(), useMarketOrders=True)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(area, self._wma)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        center = self._read(self._ema, candle.ClosePrice, candle.OpenTime)
        average = self._read(self._wma, candle.ClosePrice, candle.OpenTime)
        atr_value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        width = atr_value.GetValue[Decimal](None) if self._atr.IsFormed else None
        obv = self._obv.Process(CandleIndicatorValue(self._obv, candle)).GetValue[Decimal](None)
        volume_mean = self._read(self._obv_average, obv, candle.OpenTime)
        adx = self._adx.Process(CandleIndicatorValue(self._adx, candle)).MovingAverage
        if center is None or average is None or width is None or volume_mean is None or not self._adx.IsFormed or adx is None or adx <= self.AdxThreshold or not self._can_trade():
            return
        if self.Position > 0 and obv < volume_mean or self.Position < 0 and obv > volume_mean:
            self._move_to(Decimal.Zero)
            return
        if candle.ClosePrice > center + self.KeltnerMultiplier * width and candle.ClosePrice > average:
            self._move_to(self.Volume)
        elif candle.ClosePrice < center - self.KeltnerMultiplier * width and candle.ClosePrice < average:
            self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bober_xm_strategy()

