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
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class buying_selling_volume_strategy(Strategy):
    """Directional OHLCV pressure above its population band, confirmed by UTC-week VWAP and actual-fill ATR risk."""

    def __init__(self):
        super(buying_selling_volume_strategy, self).__init__()
        self._settings = {}
        self._settings["Length"] = self.Param("Length", 20).SetDisplay("Length", "Population window of absolute buying-minus-selling volume.", "Parameters")
        self._settings["StdDev"] = self.Param("StdDev", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StdDev", "Positive population-deviation multiplier of volume pressure.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "Wilder ATR period used to freeze entry risk.", "Parameters")
        self._settings["ProfitTargetLong"] = self.Param("ProfitTargetLong", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("ProfitTargetLong", "Long profit distance as a percentage of entry-signal ATR.", "Parameters")
        self._settings["StopLossLong"] = self.Param("StopLossLong", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("StopLossLong", "Long stop distance as a percentage of entry-signal ATR.", "Parameters")
        self._settings["ProfitTargetShort"] = self.Param("ProfitTargetShort", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("ProfitTargetShort", "Short profit distance as a percentage of entry-signal ATR.", "Parameters")
        self._settings["StopLossShort"] = self.Param("StopLossShort", Decimal.Parse("5", CultureInfo.InvariantCulture)).SetDisplay("StopLossShort", "Short stop distance as a percentage of entry-signal ATR.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = self._atr = None
        self._week = DateTime.MinValue
        self._notional = self._volume = self._entry_price = self._filled_position = self._planned_atr = self._stop_price = self._target_price = Decimal.Zero
        self.OwnTradeReceived += self._on_fill

    @property
    def Length(self):
        return self._settings["Length"].Value

    @Length.setter
    def Length(self, value):
        self._settings["Length"].Value = value

    @property
    def StdDev(self):
        return self._settings["StdDev"].Value

    @StdDev.setter
    def StdDev(self, value):
        self._settings["StdDev"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def ProfitTargetLong(self):
        return self._settings["ProfitTargetLong"].Value

    @ProfitTargetLong.setter
    def ProfitTargetLong(self, value):
        self._settings["ProfitTargetLong"].Value = value

    @property
    def StopLossLong(self):
        return self._settings["StopLossLong"].Value

    @StopLossLong.setter
    def StopLossLong(self, value):
        self._settings["StopLossLong"].Value = value

    @property
    def ProfitTargetShort(self):
        return self._settings["ProfitTargetShort"].Value

    @ProfitTargetShort.setter
    def ProfitTargetShort(self, value):
        self._settings["ProfitTargetShort"].Value = value

    @property
    def StopLossShort(self):
        return self._settings["StopLossShort"].Value

    @StopLossShort.setter
    def StopLossShort(self, value):
        self._settings["StopLossShort"].Value = value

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
        super(buying_selling_volume_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = self._atr = None
        self._week = DateTime.MinValue
        self._notional = self._volume = self._entry_price = self._filled_position = self._planned_atr = self._stop_price = self._target_price = Decimal.Zero

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Length < 2 or self.StdDev <= 0 or self.AtrLength < 1 or min(self.ProfitTargetLong, self.StopLossLong, self.ProfitTargetShort, self.StopLossShort) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.Length
        self._deviation = StandardDeviation()
        self._deviation.Length = self.Length
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        super(buying_selling_volume_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._average)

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
        price_range = candle.HighPrice - candle.LowPrice
        buying = candle.TotalVolume * (candle.ClosePrice - candle.LowPrice) / price_range if price_range > 0 else candle.TotalVolume / Decimal(2)
        selling = candle.TotalVolume - buying
        pressure = Math.Abs(buying - selling)
        center = self._read(self._average, pressure, candle.OpenTime)
        spread = self._read(self._deviation, pressure, candle.OpenTime)
        atr_value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        atr = atr_value.GetValue[Decimal](None) if self._atr.IsFormed else None
        week = candle.OpenTime.Date.AddDays(-((int(candle.OpenTime.DayOfWeek) + 6) % 7))
        if week != self._week:
            self._week = week
            self._notional = self._volume = Decimal.Zero
        self._notional += (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / Decimal(3) * candle.TotalVolume
        self._volume += candle.TotalVolume
        if center is None or spread is None or atr is None or not self._can_trade():
            return
        if self.Position != 0:
            stopped = candle.LowPrice <= self._stop_price if self.Position > 0 else candle.HighPrice >= self._stop_price
            profitable = candle.HighPrice >= self._target_price if self.Position > 0 else candle.LowPrice <= self._target_price
            if stopped or profitable:
                self._move_to(Decimal.Zero)
                return
        if self._volume <= 0 or atr <= 0 or pressure <= center + self.StdDev * spread:
            return
        vwap = self._notional / self._volume
        if buying > selling and candle.ClosePrice > vwap:
            self._planned_atr = atr
            self._move_to(self.Volume)
        elif selling > buying and candle.ClosePrice < vwap:
            self._planned_atr = atr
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
        side = Math.Sign(self.Position)
        take = self.ProfitTargetLong if side > 0 else self.ProfitTargetShort
        stop = self.StopLossLong if side > 0 else self.StopLossShort
        self._stop_price = self._entry_price - Decimal(side) * self._planned_atr * stop / Decimal(100)
        self._target_price = self._entry_price + Decimal(side) * self._planned_atr * take / Decimal(100)

    def CreateClone(self):
        return buying_selling_volume_strategy()
