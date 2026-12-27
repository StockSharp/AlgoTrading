import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ParabolicSar, ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class dubic_ema_strategy(Strategy):
    """Dubic Ema trading rules."""

    def __init__(self):
        super(dubic_ema_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 20).SetDisplay("EmaLength", "EmaLength calculation length.", "Parameters")
        self._settings["RangeLength"] = self.Param("RangeLength", 20).SetDisplay("RangeLength", "RangeLength calculation length.", "Parameters")
        self._settings["MinimumRangeAtr"] = self.Param("MinimumRangeAtr", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("MinimumRangeAtr", "MinimumRangeAtr threshold.", "Parameters")
        self._settings["MinimumAtrPercent"] = self.Param("MinimumAtrPercent", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("MinimumAtrPercent", "MinimumAtrPercent threshold.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["IsSarEnabled"] = self.Param("IsSarEnabled", False).SetDisplay("IsSarEnabled", "IsSarEnabled switch.", "Parameters")
        self._settings["StopMode"] = self.Param("StopMode", "ATR").SetDisplay("StopMode", "StopMode selection.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "StopLossPercent threshold.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def RangeLength(self):
        return self._settings["RangeLength"].Value

    @RangeLength.setter
    def RangeLength(self, value):
        self._settings["RangeLength"].Value = value

    @property
    def MinimumRangeAtr(self):
        return self._settings["MinimumRangeAtr"].Value

    @MinimumRangeAtr.setter
    def MinimumRangeAtr(self, value):
        self._settings["MinimumRangeAtr"].Value = value

    @property
    def MinimumAtrPercent(self):
        return self._settings["MinimumAtrPercent"].Value

    @MinimumAtrPercent.setter
    def MinimumAtrPercent(self, value):
        self._settings["MinimumAtrPercent"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def IsSarEnabled(self):
        return self._settings["IsSarEnabled"].Value

    @IsSarEnabled.setter
    def IsSarEnabled(self, value):
        self._settings["IsSarEnabled"].Value = value

    @property
    def StopMode(self):
        return self._settings["StopMode"].Value

    @StopMode.setter
    def StopMode(self, value):
        self._settings["StopMode"].Value = value

    @property
    def StopAtrMultiplier(self):
        return self._settings["StopAtrMultiplier"].Value

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._settings["StopAtrMultiplier"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dubic_ema_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.EmaLength, self.RangeLength, self.AtrPeriod) < 1 or min(self.MinimumRangeAtr, self.MinimumAtrPercent) < 0 or self.StopMode not in ("ATR", "Fixed") or min(self.StopAtrMultiplier, self.StopLossPercent, self.TakeProfitPercent) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dubic_ema_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self._price_area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        high = self._ema("highEma", self.EmaLength, candle.HighPrice, candle.OpenTime); low = self._ema("lowEma", self.EmaLength, candle.LowPrice, candle.OpenTime); atr = self._atr("atr", self.AtrPeriod, candle)
        highs = self._window("high", candle.HighPrice, self.RangeLength); lows = self._window("low", candle.LowPrice, self.RangeLength); sar = self._read_candle(self._indicator("sar", ParabolicSar, None), candle) if self.IsSarEnabled else None
        if high is None or low is None or atr is None or atr <= 0 or len(highs) < self.RangeLength or self.IsSarEnabled and sar is None or not self._can_trade(): return
        stop = atr * self.StopAtrMultiplier if self.StopMode == "ATR" else self._entry_price * self.StopLossPercent / Decimal(100)
        if self._risk(candle.ClosePrice, stop, self._entry_price * self.TakeProfitPercent / Decimal(100), Decimal(0)) or self.IsSarEnabled and (self.Position > 0 and candle.ClosePrice <= sar or self.Position < 0 and candle.ClosePrice >= sar): self._move_to(Decimal(0)); return
        if candle.ClosePrice <= 0 or atr * Decimal(100) / candle.ClosePrice < self.MinimumAtrPercent or max(highs) - min(lows) < self.MinimumRangeAtr * atr: return
        if candle.ClosePrice > high and self.Position <= 0: self._move_to(self.Volume)
        elif candle.ClosePrice < low and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed and not result.IsEmpty else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("highEma", "lowEma"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _track_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position): self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position): self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        if current != 0 and (Math.Sign(current) != Math.Sign(self._filled_position) or Math.Abs(current) > Math.Abs(self._filled_position)): self._best_price = self._entry_price
        self._filled_position = current

    def _risk(self, price, stop_distance, profit_distance, trailing_distance):
        if self.Position == 0: return False
        direction = Math.Sign(self.Position)
        self._best_price = max(self._best_price, price) if direction > 0 else min(self._best_price, price)
        return (stop_distance > 0 and (price - self._entry_price) * direction <= -stop_distance or profit_distance > 0 and (price - self._entry_price) * direction >= profit_distance or trailing_distance > 0 and (self._best_price - price) * direction >= trailing_distance)

    def CreateClone(self):
        return dubic_ema_strategy()
