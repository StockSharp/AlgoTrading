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
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_bands_enhanced_strategy(Strategy):
    """Long-only band dips above an EMA trend with frozen actual-entry ATR risk and an activated middle-band exit."""

    def __init__(self):
        super(bollinger_bands_enhanced_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerPeriod"] = self.Param("BollingerPeriod", 20).SetDisplay("BollingerPeriod", "Population close band length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Positive population-deviation band multiplier.", "Parameters")
        self._settings["EmaPeriod"] = self.Param("EmaPeriod", 200).SetDisplay("EmaPeriod", "Close EMA period for the low-price trend filter.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "Wilder ATR period used to freeze entry risk.", "Parameters")
        self._settings["StopAtr"] = self.Param("StopAtr", Decimal.Parse("1.75", CultureInfo.InvariantCulture)).SetDisplay("StopAtr", "Positive entry-ATR distance below the actual filled price.", "Parameters")
        self._settings["TrailAtr"] = self.Param("TrailAtr", Decimal.Parse("2.25", CultureInfo.InvariantCulture)).SetDisplay("TrailAtr", "Entry-ATR rise required before the following bar may use the middle-band exit.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = self._ema = self._atr = None
        self._entry_price = self._filled_position = self._planned_atr = self._stop_price = self._activation_price = Decimal.Zero
        self._is_trail_active = False
        self.OwnTradeReceived += self._on_fill

    @property
    def BollingerPeriod(self):
        return self._settings["BollingerPeriod"].Value

    @BollingerPeriod.setter
    def BollingerPeriod(self, value):
        self._settings["BollingerPeriod"].Value = value

    @property
    def BollingerMultiplier(self):
        return self._settings["BollingerMultiplier"].Value

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._settings["BollingerMultiplier"].Value = value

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
    def StopAtr(self):
        return self._settings["StopAtr"].Value

    @StopAtr.setter
    def StopAtr(self, value):
        self._settings["StopAtr"].Value = value

    @property
    def TrailAtr(self):
        return self._settings["TrailAtr"].Value

    @TrailAtr.setter
    def TrailAtr(self, value):
        self._settings["TrailAtr"].Value = value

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
        super(bollinger_bands_enhanced_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = self._ema = self._atr = None
        self._entry_price = self._filled_position = self._planned_atr = self._stop_price = self._activation_price = Decimal.Zero
        self._is_trail_active = False

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerPeriod < 2 or self.BollingerMultiplier <= 0 or self.EmaPeriod < 1 or self.AtrPeriod < 1 or self.StopAtr <= 0 or self.TrailAtr <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerPeriod
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerPeriod
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        super(bollinger_bands_enhanced_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)
            self._plot(area, self._ema)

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
        center = self._read(self._average, candle.ClosePrice, candle.OpenTime)
        spread = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        trend = self._read(self._ema, candle.ClosePrice, candle.OpenTime)
        atr_value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        atr = atr_value.GetValue[Decimal](None) if self._atr.IsFormed else None
        if center is None or spread is None or trend is None or atr is None or not self._can_trade():
            return
        if self.Position > 0:
            if candle.LowPrice <= self._stop_price or self._is_trail_active and candle.ClosePrice < center:
                self._move_to(Decimal.Zero)
                return
            if candle.HighPrice >= self._activation_price:
                self._is_trail_active = True
            return
        if self.Position == 0 and atr > 0 and candle.LowPrice > trend and candle.LowPrice <= center - self.BollingerMultiplier * spread:
            self._planned_atr = atr
            self._move_to(self.Volume)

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

    def _on_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position):
            self._entry_price = trade.Trade.TradePrice
            self._reset_entry_levels()
        elif Math.Abs(current) > Math.Abs(self._filled_position):
            self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
            self._reset_entry_levels()
        self._filled_position = current

    def _reset_entry_levels(self):
        self._stop_price = self._entry_price - self._planned_atr * self.StopAtr
        self._activation_price = self._entry_price + self._planned_atr * self.TrailAtr
        self._is_trail_active = False

    def CreateClone(self):
        return bollinger_bands_enhanced_strategy()
