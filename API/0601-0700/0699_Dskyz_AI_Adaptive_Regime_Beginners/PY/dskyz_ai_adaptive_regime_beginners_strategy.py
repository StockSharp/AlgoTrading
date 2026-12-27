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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, SmoothedMovingAverage, DiPlus, DiMinus, DecimalIndicatorValue, CandleIndicatorValue

class dskyz_ai_adaptive_regime_beginners_strategy(Strategy):
    """Dskyz AI Adaptive Regime Beginners trading rules."""

    def __init__(self):
        super(dskyz_ai_adaptive_regime_beginners_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 9).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 21).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._settings["AdxPeriod"] = self.Param("AdxPeriod", 14).SetDisplay("AdxPeriod", "AdxPeriod calculation length.", "Parameters")
        self._settings["AdxThreshold"] = self.Param("AdxThreshold", Decimal.Parse("20", CultureInfo.InvariantCulture)).SetDisplay("AdxThreshold", "AdxThreshold threshold.", "Parameters")
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 14).SetDisplay("AtrPeriod", "AtrPeriod calculation length.", "Parameters")
        self._settings["StopAtrMultiplier"] = self.Param("StopAtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopAtrMultiplier", "StopAtrMultiplier threshold.", "Parameters")
        self._settings["ProfitAtrMultiplier"] = self.Param("ProfitAtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("ProfitAtrMultiplier", "ProfitAtrMultiplier threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def SlowEmaLength(self):
        return self._settings["SlowEmaLength"].Value

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._settings["SlowEmaLength"].Value = value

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
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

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
        super(dskyz_ai_adaptive_regime_beginners_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.SlowEmaLength, self.AdxPeriod, self.AtrPeriod) < 1 or not 0 <= self.AdxThreshold <= 100 or min(self.StopAtrMultiplier, self.ProfitAtrMultiplier) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dskyz_ai_adaptive_regime_beginners_strategy, self).OnStarted2(time)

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
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime); adx = self._adx(self.AdxPeriod, candle); atr = self._atr("atr", self.AtrPeriod, candle)
        if any(v is None for v in (fast, slow, adx, atr)) or atr <= 0 or not self._can_trade(): return
        if self._risk(candle.ClosePrice, atr * self.StopAtrMultiplier, atr * self.ProfitAtrMultiplier, Decimal(0)): self._move_to(Decimal(0))
        elif adx >= self.AdxThreshold and fast > slow and self.Position <= 0: self._move_to(self.Volume)
        elif adx >= self.AdxThreshold and fast < slow and self.Position >= 0: self._move_to(-self.Volume)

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
            if self._price_area is not None and key in ("fast", "slow"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def _atr(self, key, length, candle):
        return self._read_candle(self._indicator(key, AverageTrueRange, length), candle)

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _adx(self, length, candle):
        plus = self._di(True, length, candle); minus = self._di(False, length, candle)
        if plus is None or minus is None: return None
        return self._read(self._indicator("adx", SmoothedMovingAverage, length), Decimal(0) if plus + minus == 0 else Decimal(100) * Math.Abs(plus - minus) / (plus + minus), candle.OpenTime)

    def _di(self, plus, length, candle):
        return self._read_candle(self._indicator("di+" if plus else "di-", DiPlus if plus else DiMinus, length), candle)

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
        return dskyz_ai_adaptive_regime_beginners_strategy()
