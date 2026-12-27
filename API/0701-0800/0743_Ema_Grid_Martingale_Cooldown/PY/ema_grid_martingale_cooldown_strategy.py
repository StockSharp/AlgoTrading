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

class ema_grid_martingale_cooldown_strategy(Strategy):
    """Ema Grid Martingale Cooldown trading rules."""

    def __init__(self):
        super(ema_grid_martingale_cooldown_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["FastEmaLength1"] = self.Param("FastEmaLength1", 9).SetDisplay("FastEmaLength1", "FastEmaLength1 calculation length.", "Parameters")
        self._settings["SlowEmaLength1"] = self.Param("SlowEmaLength1", 21).SetDisplay("SlowEmaLength1", "SlowEmaLength1 calculation length.", "Parameters")
        self._settings["FastEmaLength2"] = self.Param("FastEmaLength2", 20).SetDisplay("FastEmaLength2", "FastEmaLength2 calculation length.", "Parameters")
        self._settings["SlowEmaLength2"] = self.Param("SlowEmaLength2", 50).SetDisplay("SlowEmaLength2", "SlowEmaLength2 calculation length.", "Parameters")
        self._settings["GridStepPips"] = self.Param("GridStepPips", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("GridStepPips", "GridStepPips threshold.", "Parameters")
        self._settings["PipSize"] = self.Param("PipSize", Decimal.Parse("0", CultureInfo.InvariantCulture)).SetDisplay("PipSize", "PipSize threshold.", "Parameters")
        self._settings["IsMartingaleEnabled"] = self.Param("IsMartingaleEnabled", False).SetDisplay("IsMartingaleEnabled", "IsMartingaleEnabled switch.", "Parameters")
        self._settings["MartingaleMultiplier"] = self.Param("MartingaleMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("MartingaleMultiplier", "MartingaleMultiplier threshold.", "Parameters")
        self._settings["MaxLevels"] = self.Param("MaxLevels", 5).SetDisplay("MaxLevels", "MaxLevels calculation length.", "Parameters")
        self._settings["CooldownBars"] = self.Param("CooldownBars", 10).SetDisplay("CooldownBars", "CooldownBars calculation length.", "Parameters")
        self._settings["ExitBufferPips"] = self.Param("ExitBufferPips", Decimal.Parse("20", CultureInfo.InvariantCulture)).SetDisplay("ExitBufferPips", "ExitBufferPips threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous1 = self._previous2 = None; self._bar_index = self._level = self._last_buy_order = 0; self._closed_at = -1000000000; self._last_add_price = Decimal(0)
        self.OwnTradeReceived += self._track_grid
        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = Decimal(0)
        self.OwnTradeReceived += self._track_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def FastEmaLength1(self):
        return self._settings["FastEmaLength1"].Value

    @FastEmaLength1.setter
    def FastEmaLength1(self, value):
        self._settings["FastEmaLength1"].Value = value

    @property
    def SlowEmaLength1(self):
        return self._settings["SlowEmaLength1"].Value

    @SlowEmaLength1.setter
    def SlowEmaLength1(self, value):
        self._settings["SlowEmaLength1"].Value = value

    @property
    def FastEmaLength2(self):
        return self._settings["FastEmaLength2"].Value

    @FastEmaLength2.setter
    def FastEmaLength2(self, value):
        self._settings["FastEmaLength2"].Value = value

    @property
    def SlowEmaLength2(self):
        return self._settings["SlowEmaLength2"].Value

    @SlowEmaLength2.setter
    def SlowEmaLength2(self, value):
        self._settings["SlowEmaLength2"].Value = value

    @property
    def GridStepPips(self):
        return self._settings["GridStepPips"].Value

    @GridStepPips.setter
    def GridStepPips(self, value):
        self._settings["GridStepPips"].Value = value

    @property
    def PipSize(self):
        return self._settings["PipSize"].Value

    @PipSize.setter
    def PipSize(self, value):
        self._settings["PipSize"].Value = value

    @property
    def IsMartingaleEnabled(self):
        return self._settings["IsMartingaleEnabled"].Value

    @IsMartingaleEnabled.setter
    def IsMartingaleEnabled(self, value):
        self._settings["IsMartingaleEnabled"].Value = value

    @property
    def MartingaleMultiplier(self):
        return self._settings["MartingaleMultiplier"].Value

    @MartingaleMultiplier.setter
    def MartingaleMultiplier(self, value):
        self._settings["MartingaleMultiplier"].Value = value

    @property
    def MaxLevels(self):
        return self._settings["MaxLevels"].Value

    @MaxLevels.setter
    def MaxLevels(self, value):
        self._settings["MaxLevels"].Value = value

    @property
    def CooldownBars(self):
        return self._settings["CooldownBars"].Value

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._settings["CooldownBars"].Value = value

    @property
    def ExitBufferPips(self):
        return self._settings["ExitBufferPips"].Value

    @ExitBufferPips.setter
    def ExitBufferPips(self, value):
        self._settings["ExitBufferPips"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ema_grid_martingale_cooldown_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous1 = self._previous2 = None; self._bar_index = self._level = self._last_buy_order = 0; self._closed_at = -1000000000; self._last_add_price = Decimal(0)
        self._price_area = None
        self._indicators = {}
        self._entry_price = self._filled_position = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.FastEmaLength1, self.SlowEmaLength1, self.FastEmaLength2, self.SlowEmaLength2) < 1 or self.GridStepPips <= 0 or self.PipSize < 0 or not 1 <= self.MartingaleMultiplier <= 10 or not 1 <= self.MaxLevels <= 20 or self.CooldownBars < 0 or self.ExitBufferPips < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ema_grid_martingale_cooldown_strategy, self).OnStarted2(time)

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
        self._bar_index += 1
        fast1 = self._ema("fast1", self.FastEmaLength1, candle.ClosePrice, candle.OpenTime); slow1 = self._ema("slow1", self.SlowEmaLength1, candle.ClosePrice, candle.OpenTime); fast2 = self._ema("fast2", self.FastEmaLength2, candle.ClosePrice, candle.OpenTime); slow2 = self._ema("slow2", self.SlowEmaLength2, candle.ClosePrice, candle.OpenTime)
        if any(v is None for v in (fast1, slow1, fast2, slow2)): return
        cross = self._previous1 is not None and self._previous1 <= 0 and fast1 > slow1 and self._previous2 is not None and self._previous2 <= 0 and fast2 > slow2; self._previous1 = fast1 - slow1; self._previous2 = fast2 - slow2
        if not self._can_trade(): return
        pip = self.PipSize if self.PipSize > 0 else self.Security.PriceStep or Decimal.Parse("0.01", CultureInfo.InvariantCulture)
        if self.Position > 0 and candle.ClosePrice >= self._entry_price + self.ExitBufferPips * pip: self._move_to(Decimal(0)); return
        if self.Position == 0 and (not cross or self._bar_index - self._closed_at <= self.CooldownBars) or self.Position > 0 and (self._level >= self.MaxLevels or candle.ClosePrice > self._last_add_price - self.GridStepPips * pip): return
        maximum = self.Security.MaxVolume or Decimal(1000000); quantity = min(self.Volume, maximum)
        if self.IsMartingaleEnabled:
            for i in range(self._level): quantity = min(quantity, maximum / self.MartingaleMultiplier) * self.MartingaleMultiplier
        step = self.Security.VolumeStep or Decimal.Parse("0.001", CultureInfo.InvariantCulture); quantity = Math.Floor(quantity / step) * step
        if quantity >= (self.Security.MinVolume or step): self.BuyMarket(quantity)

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
    def _track_grid(self, subscription, trade):
        if trade.Order.Side == Sides.Buy:
            if self._last_buy_order != trade.Order.TransactionId: self._level += 1; self._last_buy_order = trade.Order.TransactionId
            self._last_add_price = trade.Trade.TradePrice
        elif self.Position == 0: self._closed_at = self._bar_index; self._level = 0

    def _track_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position): self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position): self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        self._filled_position = current

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
            if self._price_area is not None and key in ("fast1", "fast2", "slow1", "slow2"):
                line = self.DrawIndicator(self._price_area, indicator)
                chart = self._price_area.Chart

                def draw(_, value):
                    data = chart.CreateData()
                    data.Group(value.Time).Add(line, value)
                    chart.Draw(data)

                indicator.Changed += draw
        return self._indicators[key]

    def CreateClone(self):
        return ema_grid_martingale_cooldown_strategy()
