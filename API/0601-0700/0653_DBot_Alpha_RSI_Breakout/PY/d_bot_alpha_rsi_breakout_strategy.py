import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import SimpleMovingAverage, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class d_bot_alpha_rsi_breakout_strategy(Strategy):
    """Alpha RSI Breakout Strategy with finalized data and explicit inputs."""

    def __init__(self):
        super(d_bot_alpha_rsi_breakout_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["SmaLength"] = self.Param("SmaLength", 200).SetDisplay("SmaLength", "SmaLength calculation length.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "RsiLength calculation length.", "Parameters")
        self._settings["EntryRsi"] = self.Param("EntryRsi", Decimal.Parse("60", CultureInfo.InvariantCulture)).SetDisplay("EntryRsi", "EntryRsi threshold.", "Parameters")
        self._settings["StopRsi"] = self.Param("StopRsi", Decimal.Parse("40", CultureInfo.InvariantCulture)).SetDisplay("StopRsi", "StopRsi threshold.", "Parameters")
        self._settings["TakeProfitRsi"] = self.Param("TakeProfitRsi", Decimal.Parse("75", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitRsi", "TakeProfitRsi threshold.", "Parameters")
        self._settings["TrailPercent"] = self.Param("TrailPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("TrailPercent", "TrailPercent threshold.", "Parameters")
        self._settings["IsTrailingEnabled"] = self.Param("IsTrailingEnabled", True).SetDisplay("IsTrailingEnabled", "IsTrailingEnabled switch.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._sma = None; self._rsi = None; self._previous_rsi = None
        self._entry_price = self._filled_position = self._extreme = Decimal(0); self._armed = False
        self.OwnTradeReceived += self._on_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def SmaLength(self):
        return self._settings["SmaLength"].Value

    @SmaLength.setter
    def SmaLength(self, value):
        self._settings["SmaLength"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def EntryRsi(self):
        return self._settings["EntryRsi"].Value

    @EntryRsi.setter
    def EntryRsi(self, value):
        self._settings["EntryRsi"].Value = value

    @property
    def StopRsi(self):
        return self._settings["StopRsi"].Value

    @StopRsi.setter
    def StopRsi(self, value):
        self._settings["StopRsi"].Value = value

    @property
    def TakeProfitRsi(self):
        return self._settings["TakeProfitRsi"].Value

    @TakeProfitRsi.setter
    def TakeProfitRsi(self, value):
        self._settings["TakeProfitRsi"].Value = value

    @property
    def TrailPercent(self):
        return self._settings["TrailPercent"].Value

    @TrailPercent.setter
    def TrailPercent(self, value):
        self._settings["TrailPercent"].Value = value

    @property
    def IsTrailingEnabled(self):
        return self._settings["IsTrailingEnabled"].Value

    @IsTrailingEnabled.setter
    def IsTrailingEnabled(self, value):
        self._settings["IsTrailingEnabled"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(d_bot_alpha_rsi_breakout_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._sma = None; self._rsi = None; self._previous_rsi = None
        self._entry_price = self._filled_position = self._extreme = Decimal(0); self._armed = False

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.SmaLength < 1 or self.RsiLength < 1 or not (0 < self.EntryRsi < 100) or not (0 < self.TrailPercent < 100) or not (0 <= self.StopRsi < self.EntryRsi < self.TakeProfitRsi <= 100):
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._sma = SimpleMovingAverage(); self._sma.Length = self.SmaLength
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        super(d_bot_alpha_rsi_breakout_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._sma)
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
        sma = self._read(self._sma, candle.ClosePrice, candle.OpenTime); rsi = self._read(self._rsi, candle.ClosePrice, candle.OpenTime)
        previous = self._previous_rsi; self._previous_rsi = rsi
        if sma is None or rsi is None or not self._can_trade(): return
        if self.Position != 0:
            self._extreme = max(self._extreme, candle.ClosePrice)
            if rsi >= self.TakeProfitRsi: self._armed = True
            if rsi < self.StopRsi or (not self.IsTrailingEnabled and rsi >= self.TakeProfitRsi) or (self.IsTrailingEnabled and self._armed and candle.ClosePrice <= self._extreme * (Decimal(1) - self.TrailPercent / Decimal(100))): self._move_to(Decimal(0))
            return
        if previous is not None and previous <= self.EntryRsi and rsi > self.EntryRsi and candle.ClosePrice > sma: self._move_to(self.Volume)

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
        self._extreme = self._entry_price; self._armed = False

    def CreateClone(self):
        return d_bot_alpha_rsi_breakout_strategy()
