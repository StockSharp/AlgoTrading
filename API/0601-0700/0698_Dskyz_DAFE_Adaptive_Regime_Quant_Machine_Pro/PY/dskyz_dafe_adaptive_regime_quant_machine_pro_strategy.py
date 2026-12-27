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
from StockSharp.Algo.Indicators import AverageTrueRange, SmoothedMovingAverage, DiPlus, DiMinus, DecimalIndicatorValue, CandleIndicatorValue

class dskyz_dafe_adaptive_regime_quant_machine_pro_strategy(Strategy):
    """Dskyz DAFE Adaptive Regime Quant Machine Pro trading rules."""

    def __init__(self):
        super(dskyz_dafe_adaptive_regime_quant_machine_pro_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["MaLength"] = self.Param("MaLength", 50).SetDisplay("MaLength", "MaLength calculation length.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "BollingerLength calculation length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "BollingerMultiplier threshold.", "Parameters")
        self._settings["AdxPeriod"] = self.Param("AdxPeriod", 14).SetDisplay("AdxPeriod", "AdxPeriod calculation length.", "Parameters")
        self._settings["AdxThreshold"] = self.Param("AdxThreshold", Decimal.Parse("25", CultureInfo.InvariantCulture)).SetDisplay("AdxThreshold", "AdxThreshold threshold.", "Parameters")
        self._settings["SupportResistanceLength"] = self.Param("SupportResistanceLength", 20).SetDisplay("SupportResistanceLength", "SupportResistanceLength calculation length.", "Parameters")
        self._settings["NearAtr"] = self.Param("NearAtr", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("NearAtr", "NearAtr threshold.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._settings["ProfitAtrMultiplier"] = self.Param("ProfitAtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("ProfitAtrMultiplier", "ProfitAtrMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous = None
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
    def MaLength(self):
        return self._settings["MaLength"].Value

    @MaLength.setter
    def MaLength(self, value):
        self._settings["MaLength"].Value = value

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def BollingerLength(self):
        return self._settings["BollingerLength"].Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._settings["BollingerLength"].Value = value

    @property
    def BollingerMultiplier(self):
        return self._settings["BollingerMultiplier"].Value

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._settings["BollingerMultiplier"].Value = value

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
    def SupportResistanceLength(self):
        return self._settings["SupportResistanceLength"].Value

    @SupportResistanceLength.setter
    def SupportResistanceLength(self, value):
        self._settings["SupportResistanceLength"].Value = value

    @property
    def NearAtr(self):
        return self._settings["NearAtr"].Value

    @NearAtr.setter
    def NearAtr(self, value):
        self._settings["NearAtr"].Value = value

    @property
    def StopAtrMultiplier(self):
        return self._settings["StopAtrMultiplier"].Value

    @StopAtrMultiplier.setter
    def StopAtrMultiplier(self, value):
        self._settings["StopAtrMultiplier"].Value = value

    @property
    def ProfitAtrMultiplier(self):
        return self._settings["ProfitAtrMultiplier"].Value

    @ProfitAtrMultiplier.setter
    def ProfitAtrMultiplier(self, value):
        self._settings["ProfitAtrMultiplier"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(dskyz_dafe_adaptive_regime_quant_machine_pro_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous = None
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.MaLength, self.AtrPeriod, self.AdxPeriod, self.SupportResistanceLength) < 1 or self.BollingerLength < 2 or min(self.BollingerMultiplier, self.NearAtr, self.StopAtrMultiplier, self.ProfitAtrMultiplier) <= 0 or not 0 <= self.AdxThreshold <= 100:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dskyz_dafe_adaptive_regime_quant_machine_pro_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        ma = self._mean("ma", self.MaLength, candle.ClosePrice); atr = self._atr("atr", self.AtrPeriod, candle); adx = self._adx(self.AdxPeriod, candle); prices = self._window("bands", candle.ClosePrice, self.BollingerLength)
        highs = self._window("high", candle.HighPrice, self.SupportResistanceLength + 1); lows = self._window("low", candle.LowPrice, self.SupportResistanceLength + 1); previous = self._previous; self._previous = candle
        if ma is None or atr is None or atr <= 0 or adx is None or len(prices) < self.BollingerLength or len(highs) < self.SupportResistanceLength + 1 or previous is None: return
        support = min(lows[:-1]); resistance = max(highs[:-1]); middle = sum(prices, Decimal(0)) / Decimal(len(prices)); deviation = self._sd(prices) * self.BollingerMultiplier
        bullish = candle.ClosePrice > candle.OpenPrice and (candle.OpenPrice <= previous.ClosePrice and candle.ClosePrice >= previous.OpenPrice or min(candle.OpenPrice, candle.ClosePrice) - candle.LowPrice >= Decimal(2) * Math.Abs(candle.ClosePrice - candle.OpenPrice))
        bearish = candle.ClosePrice < candle.OpenPrice and (candle.OpenPrice >= previous.ClosePrice and candle.ClosePrice <= previous.OpenPrice or candle.HighPrice - max(candle.OpenPrice, candle.ClosePrice) >= Decimal(2) * Math.Abs(candle.ClosePrice - candle.OpenPrice))
        trending = adx >= self.AdxThreshold
        buy = bullish and candle.LowPrice <= support + self.NearAtr * atr and (candle.ClosePrice > ma if trending else candle.LowPrice <= middle - deviation)
        sell = bearish and candle.HighPrice >= resistance - self.NearAtr * atr and (candle.ClosePrice < ma if trending else candle.HighPrice >= middle + deviation)
        if not self._can_trade(): return
        if self._risk(candle.ClosePrice, atr * self.StopAtrMultiplier, atr * self.ProfitAtrMultiplier, Decimal(0)): self._move_to(Decimal(0))
        elif buy and self.Position <= 0: self._move_to(self.Volume)
        elif sell and self.Position >= 0: self._move_to(-self.Volume)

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

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _adx(self, length, candle):
        plus = self._di(True, length, candle); minus = self._di(False, length, candle)
        if plus is None or minus is None: return None
        return self._read(self._indicator("adx", SmoothedMovingAverage, length), Decimal(0) if plus + minus == 0 else Decimal(100) * Math.Abs(plus - minus) / (plus + minus), candle.OpenTime)

    def _di(self, plus, length, candle):
        return self._read_candle(self._indicator("di+" if plus else "di-", DiPlus if plus else DiMinus, length), candle)

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _mean(self, key, length, value):
        values = self._window(key, value, length)
        return sum(values, Decimal(0)) / Decimal(length) if len(values) == length else None

    @staticmethod
    def _sd(values):
        mean = sum(values, Decimal(0)) / Decimal(len(values))
        return Convert.ToDecimal(Math.Sqrt(float(sum(((v - mean) * (v - mean) for v in values), Decimal(0)) / Decimal(len(values)))))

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
        return dskyz_dafe_adaptive_regime_quant_machine_pro_strategy()
