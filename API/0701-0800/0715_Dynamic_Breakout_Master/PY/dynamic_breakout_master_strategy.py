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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, RelativeStrengthIndex, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class dynamic_breakout_master_strategy(Strategy):
    """Dynamic Breakout Master trading rules."""

    def __init__(self):
        super(dynamic_breakout_master_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["DonchianLength"] = self.Param("DonchianLength", 20).SetDisplay("DonchianLength", "DonchianLength calculation length.", "Parameters")
        self._settings["Ma1Length"] = self.Param("Ma1Length", 20).SetDisplay("Ma1Length", "Ma1Length calculation length.", "Parameters")
        self._settings["Ma2Length"] = self.Param("Ma2Length", 50).SetDisplay("Ma2Length", "Ma2Length calculation length.", "Parameters")
        self._settings["Ma1IsEma"] = self.Param("Ma1IsEma", True).SetDisplay("Ma1IsEma", "Ma1IsEma switch.", "Parameters")
        self._settings["Ma2IsEma"] = self.Param("Ma2IsEma", True).SetDisplay("Ma2IsEma", "Ma2IsEma switch.", "Parameters")
        self._settings["RsiPeriod"] = self.Param("RsiPeriod", 14).SetDisplay("RsiPeriod", "RsiPeriod calculation length.", "Parameters")
        self._settings["RsiOversold"] = self.Param("RsiOversold", Decimal.Parse("30", CultureInfo.InvariantCulture)).SetDisplay("RsiOversold", "RsiOversold threshold.", "Parameters")
        self._settings["RsiOverbought"] = self.Param("RsiOverbought", Decimal.Parse("70", CultureInfo.InvariantCulture)).SetDisplay("RsiOverbought", "RsiOverbought threshold.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "AtrMultiplier threshold.", "Parameters")
        self._settings["VolumeLength"] = self.Param("VolumeLength", 20).SetDisplay("VolumeLength", "VolumeLength calculation length.", "Parameters")
        self._settings["TradingStartHour"] = self.Param("TradingStartHour", 0).SetDisplay("TradingStartHour", "TradingStartHour calculation length.", "Parameters")
        self._settings["TradingEndHour"] = self.Param("TradingEndHour", 24).SetDisplay("TradingEndHour", "TradingEndHour calculation length.", "Parameters")
        self._settings["RiskPerTrade"] = self.Param("RiskPerTrade", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("RiskPerTrade", "RiskPerTrade threshold.", "Parameters")
        self._settings["RewardRatio"] = self.Param("RewardRatio", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("RewardRatio", "RewardRatio threshold.", "Parameters")
        self._settings["AccountSize"] = self.Param("AccountSize", Decimal.Parse("100000", CultureInfo.InvariantCulture)).SetDisplay("AccountSize", "AccountSize threshold.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._settings["TrailingStopAtrMultiplier"] = self.Param("TrailingStopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TrailingStopAtrMultiplier", "TrailingStopAtrMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._breakout_side = 0; self._breakout_level = Decimal(0)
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
    def DonchianLength(self):
        return self._settings["DonchianLength"].Value

    @DonchianLength.setter
    def DonchianLength(self, value):
        self._settings["DonchianLength"].Value = value

    @property
    def Ma1Length(self):
        return self._settings["Ma1Length"].Value

    @Ma1Length.setter
    def Ma1Length(self, value):
        self._settings["Ma1Length"].Value = value

    @property
    def Ma2Length(self):
        return self._settings["Ma2Length"].Value

    @Ma2Length.setter
    def Ma2Length(self, value):
        self._settings["Ma2Length"].Value = value

    @property
    def IsMa1Ema(self):
        return self._settings["Ma1IsEma"].Value

    @IsMa1Ema.setter
    def IsMa1Ema(self, value):
        self._settings["Ma1IsEma"].Value = value

    @property
    def IsMa2Ema(self):
        return self._settings["Ma2IsEma"].Value

    @IsMa2Ema.setter
    def IsMa2Ema(self, value):
        self._settings["Ma2IsEma"].Value = value

    @property
    def RsiPeriod(self):
        return self._settings["RsiPeriod"].Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._settings["RsiPeriod"].Value = value

    @property
    def RsiOversold(self):
        return self._settings["RsiOversold"].Value

    @RsiOversold.setter
    def RsiOversold(self, value):
        self._settings["RsiOversold"].Value = value

    @property
    def RsiOverbought(self):
        return self._settings["RsiOverbought"].Value

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._settings["RsiOverbought"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

    @property
    def VolumeLength(self):
        return self._settings["VolumeLength"].Value

    @VolumeLength.setter
    def VolumeLength(self, value):
        self._settings["VolumeLength"].Value = value

    @property
    def TradingStartHour(self):
        return self._settings["TradingStartHour"].Value

    @TradingStartHour.setter
    def TradingStartHour(self, value):
        self._settings["TradingStartHour"].Value = value

    @property
    def TradingEndHour(self):
        return self._settings["TradingEndHour"].Value

    @TradingEndHour.setter
    def TradingEndHour(self, value):
        self._settings["TradingEndHour"].Value = value

    @property
    def RiskPerTrade(self):
        return self._settings["RiskPerTrade"].Value

    @RiskPerTrade.setter
    def RiskPerTrade(self, value):
        self._settings["RiskPerTrade"].Value = value

    @property
    def RewardRatio(self):
        return self._settings["RewardRatio"].Value

    @RewardRatio.setter
    def RewardRatio(self, value):
        self._settings["RewardRatio"].Value = value

    @property
    def AccountSize(self):
        return self._settings["AccountSize"].Value

    @AccountSize.setter
    def AccountSize(self, value):
        self._settings["AccountSize"].Value = value

    @property
    def StopAtrMultiplier(self):
        return self._settings["StopAtrMultiplier"].Value

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._settings["StopAtrMultiplier"].Value = value

    @property
    def TrailingStopAtrMultiplier(self):
        return self._settings["TrailingStopAtrMultiplier"].Value

    @TrailingStopAtrMultiplier.setter
    def TrailingStopAtrMultiplier(self, value):
        self._settings["TrailingStopAtrMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dynamic_breakout_master_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._breakout_side = 0; self._breakout_level = Decimal(0)
        self._price_area = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.DonchianLength, self.Ma1Length, self.Ma2Length, self.RsiPeriod, self.AtrPeriod, self.VolumeLength) < 1 or not 0 <= self.RsiOversold < self.RsiOverbought <= 100 or self.AtrMultiplier < 0 or not 0 <= self.TradingStartHour <= 23 or not 0 <= self.TradingEndHour <= 24 or self.TradingStartHour == self.TradingEndHour or not 0 < self.RiskPerTrade <= 100 or min(self.RewardRatio, self.AccountSize, self.StopAtrMultiplier) <= 0 or self.TrailingStopAtrMultiplier < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dynamic_breakout_master_strategy, self).OnStarted2(time)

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
        ma1 = self._ema("ma1", self.Ma1Length, candle.ClosePrice, candle.OpenTime) if self.IsMa1Ema else self._mean("ma1", self.Ma1Length, candle.ClosePrice); ma2 = self._ema("ma2", self.Ma2Length, candle.ClosePrice, candle.OpenTime) if self.IsMa2Ema else self._mean("ma2", self.Ma2Length, candle.ClosePrice)
        rsi = self._rsi("rsi", self.RsiPeriod, candle.ClosePrice, candle.OpenTime); atr = self._atr("atr", self.AtrPeriod, candle); volumes = self._window("volume", candle.TotalVolume, self.VolumeLength + 1)
        highs = self._window("high", candle.HighPrice, self.DonchianLength + 1); lows = self._window("low", candle.LowPrice, self.DonchianLength + 1)
        if any(v is None for v in (ma1, ma2, rsi, atr)) or atr <= 0 or len(volumes) < self.VolumeLength + 1 or len(highs) < self.DonchianLength + 1: return
        upper = max(highs[:-1]); lower = min(lows[:-1]); up = candle.ClosePrice > upper; down = candle.ClosePrice < lower
        if up: self._breakout_side = 1; self._breakout_level = upper
        elif down: self._breakout_side = -1; self._breakout_level = lower
        pullback_long = self._breakout_side == 1 and candle.LowPrice <= self._breakout_level and candle.ClosePrice > self._breakout_level; pullback_short = self._breakout_side == -1 and candle.HighPrice >= self._breakout_level and candle.ClosePrice < self._breakout_level
        if not self._can_trade(): return
        if self.Position != 0 and (self._risk(candle.ClosePrice, atr * self.StopAtrMultiplier, atr * self.StopAtrMultiplier * self.RewardRatio, atr * self.TrailingStopAtrMultiplier) or self.Position > 0 and (rsi >= self.RsiOverbought or ma1 < ma2) or self.Position < 0 and (rsi <= self.RsiOversold or ma1 > ma2)): self._move_to(Decimal(0)); return
        if rsi <= self.RsiOversold or rsi >= self.RsiOverbought or atr <= self.AtrMultiplier or candle.TotalVolume <= sum(volumes[:-1], Decimal(0)) / Decimal(self.VolumeLength) or not self._in_session(candle.OpenTime, self.TradingStartHour, self.TradingEndHour): return
        step = self.Security.VolumeStep or Decimal.Parse("0.001", CultureInfo.InvariantCulture); quantity = Math.Floor(min(self.AccountSize * self.RiskPerTrade / Decimal(100) / (atr * self.StopAtrMultiplier), self.Security.MaxVolume or Decimal.MaxValue) / step) * step
        if quantity < (self.Security.MinVolume or step): return
        if (up or pullback_long) and ma1 > ma2 and self.Position <= 0: self._move_to(quantity)
        elif (down or pullback_short) and ma1 < ma2 and self.Position >= 0: self._move_to(-quantity)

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

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("ma1", "ma2"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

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
        return dynamic_breakout_master_strategy()
    @staticmethod
    def _in_session(time, start, end):
        return start <= time.Hour < end if start < end else time.Hour >= start or time.Hour < end
