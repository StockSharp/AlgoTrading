import clr

clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)
clr.AddReference("System.Drawing.Primitives")
from System.Drawing import Color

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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ema_crossover_take_profit_strategy(Strategy):
    """EMA Crossover Take Profit trading rules."""

    def __init__(self):
        super(ema_crossover_take_profit_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 20).SetDisplay("FastEmaLength", "FastEmaLength calculation length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 50).SetDisplay("SlowEmaLength", "SlowEmaLength calculation length.", "Parameters")
        self._settings["ReferenceEmaLength"] = self.Param("ReferenceEmaLength", 200).SetDisplay("ReferenceEmaLength", "ReferenceEmaLength calculation length.", "Parameters")
        self._settings["TargetMultiplier1"] = self.Param("TargetMultiplier1", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("TargetMultiplier1", "TargetMultiplier1 threshold.", "Parameters")
        self._settings["TargetMultiplier2"] = self.Param("TargetMultiplier2", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TargetMultiplier2", "TargetMultiplier2 threshold.", "Parameters")
        self._settings["TargetMultiplier3"] = self.Param("TargetMultiplier3", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("TargetMultiplier3", "TargetMultiplier3 threshold.", "Parameters")
        self._settings["TargetMultiplier4"] = self.Param("TargetMultiplier4", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("TargetMultiplier4", "TargetMultiplier4 threshold.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "StopLossPercent threshold.", "Parameters")
        self._candle_element = None
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = self.ReferenceEma = None; self._signal_range = Decimal(0); self.CandleDirection = 0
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
    def ReferenceEmaLength(self):
        return self._settings["ReferenceEmaLength"].Value

    @ReferenceEmaLength.setter
    def ReferenceEmaLength(self, value):
        self._settings["ReferenceEmaLength"].Value = value

    @property
    def TargetMultiplier1(self):
        return self._settings["TargetMultiplier1"].Value

    @TargetMultiplier1.setter
    def TargetMultiplier1(self, value):
        self._settings["TargetMultiplier1"].Value = value

    @property
    def TargetMultiplier2(self):
        return self._settings["TargetMultiplier2"].Value

    @TargetMultiplier2.setter
    def TargetMultiplier2(self, value):
        self._settings["TargetMultiplier2"].Value = value

    @property
    def TargetMultiplier3(self):
        return self._settings["TargetMultiplier3"].Value

    @TargetMultiplier3.setter
    def TargetMultiplier3(self, value):
        self._settings["TargetMultiplier3"].Value = value

    @property
    def TargetMultiplier4(self):
        return self._settings["TargetMultiplier4"].Value

    @TargetMultiplier4.setter
    def TargetMultiplier4(self, value):
        self._settings["TargetMultiplier4"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_crossover_take_profit_strategy, self).OnReseted()
        self._candle_element = None
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = self.ReferenceEma = None; self._signal_range = Decimal(0); self.CandleDirection = 0
        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength, self.SlowEmaLength, self.ReferenceEmaLength) < 1 or not 0 < self.TargetMultiplier1 < self.TargetMultiplier2 < self.TargetMultiplier3 < self.TargetMultiplier4 or self.StopLossPercent <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_crossover_take_profit_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self._price_area = self.CreateChartArea()
        if area is not None:
            self._candle_element = self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._ema("fast", self.FastEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.SlowEmaLength, candle.ClosePrice, candle.OpenTime); self.ReferenceEma = self._ema("reference", self.ReferenceEmaLength, candle.ClosePrice, candle.OpenTime)
        if fast is None or slow is None: return
        self.CandleDirection = Math.Sign(fast - slow)
        if self._candle_element is not None:
            chart = self.GetChart(); data = chart.CreateData(); data.Group(candle.OpenTime).Add(self._candle_element, Nullable[Color](Color.Green if self.CandleDirection >= 0 else Color.Red)); chart.Draw(data)
        before = self._previous_difference; self._previous_difference = fast - slow
        if not self._can_trade(): return
        if self.Position != 0 and (self._risk(candle.ClosePrice, self._entry_price * self.StopLossPercent / Decimal(100), Decimal(0), Decimal(0)) or any((candle.ClosePrice - target) * Math.Sign(self.Position) >= 0 for target in self.TargetPrices)): self._move_to(Decimal(0)); return
        if candle.HighPrice <= candle.LowPrice: return
        if before is not None and before <= 0 and fast > slow and self.Position <= 0: self._signal_range = candle.HighPrice - candle.LowPrice; self._move_to(self.Volume)
        elif before is not None and before >= 0 and fast < slow and self.Position >= 0: self._signal_range = candle.HighPrice - candle.LowPrice; self._move_to(-self.Volume)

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
    @property
    def TargetPrices(self):
        return [] if self.Position == 0 else [self._entry_price + Math.Sign(self.Position) * self._signal_range * m for m in (self.TargetMultiplier1, self.TargetMultiplier2, self.TargetMultiplier3, self.TargetMultiplier4)]

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("fast", "slow", "reference"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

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
        return ema_crossover_take_profit_strategy()
