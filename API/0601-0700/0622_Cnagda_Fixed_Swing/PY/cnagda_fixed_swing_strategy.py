import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import RelativeStrengthIndex, ExponentialMovingAverage, WeightedMovingAverage, SimpleMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class cnagda_fixed_swing_strategy(Strategy):
    """Cnagda Fixed Swing Strategy"""

    def __init__(self):
        super(cnagda_fixed_swing_strategy, self).__init__()
        self._settings = {}
        self._settings["IsRsiMode"] = self.Param("IsRsiMode", True).SetDisplay("IsRsiMode", "Use RSI EMA crossings, otherwise HA close EMA/WMA crossings.", "Parameters")
        self._settings["SwingLookback"] = self.Param("SwingLookback", 10).SetDisplay("SwingLookback", "Raw-candle swing stop window.", "Parameters")
        self._settings["RiskReward"] = self.Param("RiskReward", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("RiskReward", "Profit distance divided by actual entry risk.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI on Heikin Ashi close.", "Parameters")
        self._settings["FastLength"] = self.Param("FastLength", 5).SetDisplay("FastLength", "Fast EMA length.", "Parameters")
        self._settings["SlowLength"] = self.Param("SlowLength", 20).SetDisplay("SlowLength", "Slow RSI EMA or HA close WMA length.", "Parameters")
        self._settings["VolumeLength"] = self.Param("VolumeLength", 20).SetDisplay("VolumeLength", "Current-inclusive volume SMA.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self.OwnTradeReceived += self._on_fill
        self._rsi = self._fast = self._slow = self._volume = None
        self._swings = []
        self._previous_fast = self._previous_slow = None
        self._planned_stop = Decimal(0)

    @property
    def IsRsiMode(self):
        return self._settings["IsRsiMode"].Value

    @IsRsiMode.setter
    def IsRsiMode(self, value):
        self._settings["IsRsiMode"].Value = value

    @property
    def SwingLookback(self):
        return self._settings["SwingLookback"].Value

    @SwingLookback.setter
    def SwingLookback(self, value):
        self._settings["SwingLookback"].Value = value

    @property
    def RiskReward(self):
        return self._settings["RiskReward"].Value

    @RiskReward.setter
    def RiskReward(self, value):
        self._settings["RiskReward"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def FastLength(self):
        return self._settings["FastLength"].Value

    @FastLength.setter
    def FastLength(self, value):
        self._settings["FastLength"].Value = value

    @property
    def SlowLength(self):
        return self._settings["SlowLength"].Value

    @SlowLength.setter
    def SlowLength(self, value):
        self._settings["SlowLength"].Value = value

    @property
    def VolumeLength(self):
        return self._settings["VolumeLength"].Value

    @VolumeLength.setter
    def VolumeLength(self, value):
        self._settings["VolumeLength"].Value = value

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
        super(cnagda_fixed_swing_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self._rsi = self._fast = self._slow = self._volume = None
        self._swings = []
        self._previous_fast = self._previous_slow = None
        self._planned_stop = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.SwingLookback < 1 or self.RiskReward <= 0 or self.RsiLength < 1 or self.FastLength < 1 or self.SlowLength <= self.FastLength or self.VolumeLength < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        self._fast = ExponentialMovingAverage(); self._fast.Length = self.FastLength
        self._slow = ExponentialMovingAverage() if self.IsRsiMode else WeightedMovingAverage(); self._slow.Length = self.SlowLength
        self._volume = SimpleMovingAverage(); self._volume.Length = self.VolumeLength
        super(cnagda_fixed_swing_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._rsi)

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
        ha_close = (candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / Decimal(4)
        rsi = self._read(self._rsi, ha_close, candle.OpenTime); volume = self._read(self._volume, candle.TotalVolume, candle.OpenTime)
        source = rsi if self.IsRsiMode else ha_close; fast = slow = None
        if source is not None: fast = self._read(self._fast, source, candle.OpenTime); slow = self._read(self._slow, source, candle.OpenTime)
        pf, pl = self._previous_fast, self._previous_slow; self._previous_fast, self._previous_slow = fast, slow
        self._swings.append((candle.HighPrice, candle.LowPrice))
        if len(self._swings) > self.SwingLookback: self._swings.pop(0)
        if not self._can_trade(): return
        if self.Position != 0:
            if (candle.LowPrice <= self._stop_price or candle.HighPrice >= self._target_price) if self.Position > 0 else (candle.HighPrice >= self._stop_price or candle.LowPrice <= self._target_price): self._move_to(Decimal(0))
            return
        if len(self._swings) != self.SwingLookback or fast is None or slow is None or pf is None or pl is None or (self.IsRsiMode and (volume is None or candle.TotalVolume <= volume)): return
        if pf <= pl and fast > slow: self._planned_stop = min(v[1] for v in self._swings); self._move_to(self.Volume)
        elif pf >= pl and fast < slow: self._planned_stop = max(v[0] for v in self._swings); self._move_to(-self.Volume)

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
        side = Decimal(Math.Sign(self.Position)); self._stop_price = self._planned_stop
        self._target_price = self._entry_price + side * self.RiskReward * max(Decimal(0), side * (self._entry_price - self._planned_stop))

    def CreateClone(self):
        return cnagda_fixed_swing_strategy()
