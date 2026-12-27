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

class donchian_zig_zag_lux_algo_strategy(Strategy):
    """Donchian Zig Zag LuxAlgo trading rules."""

    def __init__(self):
        super(donchian_zig_zag_lux_algo_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["DonchianLength"] = self.Param("DonchianLength", 20).SetDisplay("DonchianLength", "DonchianLength calculation length.", "Parameters")
        self._settings["BounceSpeed"] = self.Param("BounceSpeed", 3).SetDisplay("BounceSpeed", "BounceSpeed calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._touch = self._bounce = 0; self._previous_close = self._zigzag = None
        self._windows = {}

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
    def BounceSpeed(self):
        return self._settings["BounceSpeed"].Value

    @BounceSpeed.setter
    def BounceSpeed(self, value):
        self._settings["BounceSpeed"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(donchian_zig_zag_lux_algo_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._touch = self._bounce = 0; self._previous_close = self._zigzag = None
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.DonchianLength < 2 or self.BounceSpeed < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(donchian_zig_zag_lux_algo_strategy, self).OnStarted2(time)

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
        highs = self._window("high", candle.HighPrice, self.DonchianLength + 1); lows = self._window("low", candle.LowPrice, self.DonchianLength + 1); prior_close = self._previous_close; self._previous_close = candle.ClosePrice
        if len(highs) < self.DonchianLength + 1: return
        upper = max(highs[:-1]); lower = min(lows[:-1]); direction = 0
        if candle.LowPrice <= lower: self._touch = 1; self._bounce = 0; self._zigzag = candle.LowPrice
        elif candle.HighPrice >= upper: self._touch = -1; self._bounce = 0; self._zigzag = candle.HighPrice
        elif self._touch != 0 and prior_close is not None:
            self._bounce = self._bounce + 1 if (candle.ClosePrice - prior_close) * self._touch > 0 else 0
            if self._bounce >= self.BounceSpeed and (candle.ClosePrice - self._zigzag) * self._touch > 0: direction = self._touch; self._touch = self._bounce = 0
        if not self._can_trade(): return
        if direction > 0 and self.Position <= 0: self._move_to(self.Volume)
        elif direction < 0 and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def CreateClone(self):
        return donchian_zig_zag_lux_algo_strategy()
