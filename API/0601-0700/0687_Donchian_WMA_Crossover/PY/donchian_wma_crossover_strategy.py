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

class donchian_wma_crossover_strategy(Strategy):
    """Donchian WMA Crossover trading rules."""

    def __init__(self):
        super(donchian_wma_crossover_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["DonchianLength"] = self.Param("DonchianLength", 7).SetDisplay("DonchianLength", "DonchianLength calculation length.", "Parameters")
        self._settings["WmaLength"] = self.Param("WmaLength", 62).SetDisplay("WmaLength", "WmaLength calculation length.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("0.01", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["TradingYear"] = self.Param("TradingYear", 2025).SetDisplay("TradingYear", "TradingYear calculation length.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = self._previous_wma = None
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
    def WmaLength(self):
        return self._settings["WmaLength"].Value

    @WmaLength.setter
    def WmaLength(self, value):
        self._settings["WmaLength"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    @property
    def TradingYear(self):
        return self._settings["TradingYear"].Value

    @TradingYear.setter
    def TradingYear(self, value):
        self._settings["TradingYear"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(donchian_wma_crossover_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = self._previous_wma = None
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.DonchianLength, self.WmaLength) < 1 or self.TakeProfitPercent <= 0 or not 1 <= self.TradingYear <= 9999:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(donchian_wma_crossover_strategy, self).OnStarted2(time)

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
        lows = self._window("low", candle.LowPrice, self.DonchianLength); wma = self._wma("close", self.WmaLength, candle.ClosePrice)
        if len(lows) < self.DonchianLength or wma is None: return
        difference = min(lows) - wma; before = self._previous_difference; before_wma = self._previous_wma; self._previous_difference = difference; self._previous_wma = wma
        if not self._can_trade(): return
        if self.Position > 0 and (candle.OpenTime.Year != self.TradingYear or self._risk(candle.ClosePrice, Decimal(0), self._entry_price * self.TakeProfitPercent / Decimal(100), Decimal(0)) or before is not None and before >= 0 and difference < 0 and wma < before_wma): self._move_to(Decimal(0))
        elif self.Position == 0 and candle.OpenTime.Year == self.TradingYear and before is not None and before <= 0 and difference > 0: self._move_to(self.Volume)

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

    def _wma(self, key, length, value):
        values = self._window(key, value, length)
        return sum((v * Decimal(i + 1) for i, v in enumerate(values)), Decimal(0)) / (Decimal(length) * Decimal(length + 1) / Decimal(2)) if len(values) == length else None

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
        return donchian_wma_crossover_strategy()
