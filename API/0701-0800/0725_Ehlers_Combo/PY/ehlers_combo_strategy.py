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

class ehlers_combo_strategy(Strategy):
    """Ehlers Combo trading rules."""

    def __init__(self):
        super(ehlers_combo_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Length"] = self.Param("Length", 20).SetDisplay("Length", "Length calculation length.", "Parameters")
        self._settings["RmsLength"] = self.Param("RmsLength", 10).SetDisplay("RmsLength", "RmsLength calculation length.", "Parameters")
        self._settings["SnrThreshold"] = self.Param("SnrThreshold", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("SnrThreshold", "SnrThreshold threshold.", "Parameters")
        self._settings["ExitLength"] = self.Param("ExitLength", 5).SetDisplay("ExitLength", "ExitLength calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._hp1 = self._hp2 = self._trend1 = self._trend2 = self._osc1 = self._osc2 = self._fish = self._clock_position = Decimal(0); self._bars_held = 0
        self.OwnTradeReceived += self._reset_clock
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def Length(self):
        return self._settings["Length"].Value

    @Length.setter
    def Length(self, value):
        self._settings["Length"].Value = value

    @property
    def RmsLength(self):
        return self._settings["RmsLength"].Value

    @RmsLength.setter
    def RmsLength(self, value):
        self._settings["RmsLength"].Value = value

    @property
    def SnrThreshold(self):
        return self._settings["SnrThreshold"].Value

    @SnrThreshold.setter
    def SnrThreshold(self, value):
        self._settings["SnrThreshold"].Value = value

    @property
    def ExitLength(self):
        return self._settings["ExitLength"].Value

    @ExitLength.setter
    def ExitLength(self, value):
        self._settings["ExitLength"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(ehlers_combo_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._hp1 = self._hp2 = self._trend1 = self._trend2 = self._osc1 = self._osc2 = self._fish = self._clock_position = Decimal(0); self._bars_held = 0
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Length < 4 or self.RmsLength < 2 or self.SnrThreshold < 0 or self.ExitLength < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(ehlers_combo_strategy, self).OnStarted2(time)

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
        prices = self._window("price", candle.ClosePrice, 3)
        if len(prices) < 3: self._trend2 = self._trend1; self._trend1 = candle.ClosePrice; return
        angle = Math.PI * Math.Sqrt(2.0) / self.Length; high_angle = 0.707 * 2.0 * Math.PI / self.Length; high_alpha = Convert.ToDecimal((Math.Cos(high_angle) + Math.Sin(high_angle) - 1.0) / Math.Cos(high_angle))
        hp = (Decimal(1) - high_alpha / Decimal(2)) * (Decimal(1) - high_alpha / Decimal(2)) * (prices[2] - Decimal(2) * prices[1] + prices[0]) + Decimal(2) * (Decimal(1) - high_alpha) * self._hp1 - (Decimal(1) - high_alpha) * (Decimal(1) - high_alpha) * self._hp2
        decycler = candle.ClosePrice - hp; self._hp2 = self._hp1; self._hp1 = hp
        alpha = Decimal(2) / Decimal(self.Length + 1); trend = (alpha - alpha * alpha / Decimal(4)) * prices[2] + alpha * alpha / Decimal(2) * prices[1] - (alpha - Decimal(3) * alpha * alpha / Decimal(4)) * prices[0] + Decimal(2) * (Decimal(1) - alpha) * self._trend1 - (Decimal(1) - alpha) * (Decimal(1) - alpha) * self._trend2
        trigger = Decimal(2) * trend - self._trend2; self._trend2 = self._trend1; self._trend1 = trend
        derivative = prices[2] - prices[0]; squares = self._window("rms", derivative * derivative, self.RmsLength); decycles = self._window("decycle", decycler, self.RmsLength); noise = self._window("noise", hp * hp, self.RmsLength)
        if len(squares) < self.RmsLength: return
        rms = Math.Sqrt(float(sum(squares, Decimal(0)) / Decimal(len(squares)))); fish = Decimal(0) if rms == 0 else Convert.ToDecimal(Math.Tanh(float(derivative) / rms))
        a = Convert.ToDecimal(Math.Exp(-angle)); c2 = Convert.ToDecimal(2.0 * Math.Exp(-angle) * Math.Cos(angle)); c3 = -a * a
        oscillator = (Decimal(1) - c2 - c3) * (fish + self._fish) / Decimal(2) + c2 * self._osc1 + c3 * self._osc2; self._osc2 = self._osc1; self._osc1 = oscillator; self._fish = fish
        center = sum(decycles, Decimal(0)) / Decimal(len(decycles)); signal_variance = sum(((v - center) * (v - center) for v in decycles), Decimal(0)) / Decimal(len(decycles)); noise_variance = sum(noise, Decimal(0)) / Decimal(len(noise)); snr = Decimal.MaxValue if noise_variance == 0 and signal_variance > 0 else Decimal(0) if noise_variance == 0 else signal_variance / noise_variance
        if self.Position != 0: self._bars_held += 1
        if not self._can_trade(): return
        if self.Position != 0 and self._bars_held >= self.ExitLength and (self.Position > 0 and trigger < trend or self.Position < 0 and trigger > trend): self._move_to(Decimal(0))
        elif snr >= self.SnrThreshold and oscillator > 0 and candle.ClosePrice > decycler and trigger > trend and self.Position <= 0: self._move_to(self.Volume)
        elif snr >= self.SnrThreshold and oscillator < 0 and candle.ClosePrice < decycler and trigger < trend and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)
    def _reset_clock(self, subscription, trade):
        if Math.Sign(self.Position) != Math.Sign(self._clock_position): self._bars_held = 0
        self._clock_position = self.Position

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def CreateClone(self):
        return ehlers_combo_strategy()
