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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ema_crossover_short_focus_trailing_stop_strategy(Strategy):
    """EMA Crossover Short Focus Trailing Stop trading rules."""

    def __init__(self):
        super(ema_crossover_short_focus_trailing_stop_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["ShortEmaLength"] = self.Param("ShortEmaLength", 13).SetDisplay("ShortEmaLength", "ShortEmaLength calculation length.", "Parameters")
        self._settings["MidEmaLength"] = self.Param("MidEmaLength", 25).SetDisplay("MidEmaLength", "MidEmaLength calculation length.", "Parameters")
        self._settings["LongEmaLength"] = self.Param("LongEmaLength", 33).SetDisplay("LongEmaLength", "LongEmaLength calculation length.", "Parameters")
        self._settings["TrailDistance"] = self.Param("TrailDistance", Decimal.Parse("10", CultureInfo.InvariantCulture)).SetDisplay("TrailDistance", "TrailDistance threshold.", "Parameters")
        self._settings["TrailOffset"] = self.Param("TrailOffset", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TrailOffset", "TrailOffset threshold.", "Parameters")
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
    def ShortEmaLength(self):
        return self._settings["ShortEmaLength"].Value

    @ShortEmaLength.setter
    def ShortEmaLength(self, value):
        self._settings["ShortEmaLength"].Value = value

    @property
    def MidEmaLength(self):
        return self._settings["MidEmaLength"].Value

    @MidEmaLength.setter
    def MidEmaLength(self, value):
        self._settings["MidEmaLength"].Value = value

    @property
    def LongEmaLength(self):
        return self._settings["LongEmaLength"].Value

    @LongEmaLength.setter
    def LongEmaLength(self, value):
        self._settings["LongEmaLength"].Value = value

    @property
    def TrailDistance(self):
        return self._settings["TrailDistance"].Value

    @TrailDistance.setter
    def TrailDistance(self, value):
        self._settings["TrailDistance"].Value = value

    @property
    def TrailOffset(self):
        return self._settings["TrailOffset"].Value

    @TrailOffset.setter
    def TrailOffset(self, value):
        self._settings["TrailOffset"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_crossover_short_focus_trailing_stop_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None

        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.ShortEmaLength, self.MidEmaLength, self.LongEmaLength) < 1 or self.TrailDistance <= 0 or self.TrailOffset < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_crossover_short_focus_trailing_stop_strategy, self).OnStarted2(time)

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
        fast = self._ema("fast", self.ShortEmaLength, candle.ClosePrice, candle.OpenTime); middle = self._ema("middle", self.MidEmaLength, candle.ClosePrice, candle.OpenTime); slow = self._ema("slow", self.LongEmaLength, candle.ClosePrice, candle.OpenTime)
        if any(v is None for v in (fast, middle, slow)) or not self._can_trade(): return
        self._risk(candle.ClosePrice, Decimal(0), Decimal(0), Decimal(0)); step = self.Security.PriceStep or Decimal.Parse("0.01", CultureInfo.InvariantCulture)
        trailing = self.Position != 0 and (self._best_price - self._entry_price) * Math.Sign(self.Position) >= self.TrailOffset * step and (self._best_price - candle.ClosePrice) * Math.Sign(self.Position) >= self.TrailDistance * step
        if self.Position > 0 and (fast < slow or trailing) or self.Position < 0 and (fast > middle or trailing): self._move_to(Decimal(0))
        elif fast >= slow and self.Position <= 0: self._move_to(self.Volume)
        elif fast < slow and self.Position >= 0: self._move_to(-self.Volume)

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
            if self._price_area is not None and key in ("fast", "middle", "slow"):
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
        return ema_crossover_short_focus_trailing_stop_strategy()
