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

class earnings_trading_strategy(Strategy):
    """Earnings Trading trading rules."""

    def __init__(self):
        super(earnings_trading_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["EntryDate1"] = self.Param("EntryDate1", DateTime.MaxValue).SetDisplay("EntryDate1", "First explicitly configured UTC entry date; MaxValue disables the slot.", "Parameters")
        self._settings["ExitDate1"] = self.Param("ExitDate1", DateTime.MaxValue).SetDisplay("ExitDate1", "First explicitly configured UTC exit date.", "Parameters")
        self._settings["EntryDate2"] = self.Param("EntryDate2", DateTime.MaxValue).SetDisplay("EntryDate2", "Second explicitly configured UTC entry date.", "Parameters")
        self._settings["ExitDate2"] = self.Param("ExitDate2", DateTime.MaxValue).SetDisplay("ExitDate2", "Second explicitly configured UTC exit date.", "Parameters")
        self._settings["Direction"] = self.Param("Direction", "Long").SetDisplay("Direction", "Direction selection.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self.OwnTradeReceived += self._enter_fill
        self._entered = [False, False]; self._active_slot = -1

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def EntryDate1(self):
        return self._settings["EntryDate1"].Value

    @EntryDate1.setter
    def EntryDate1(self, value):
        self._settings["EntryDate1"].Value = value

    @property
    def ExitDate1(self):
        return self._settings["ExitDate1"].Value

    @ExitDate1.setter
    def ExitDate1(self, value):
        self._settings["ExitDate1"].Value = value

    @property
    def EntryDate2(self):
        return self._settings["EntryDate2"].Value

    @EntryDate2.setter
    def EntryDate2(self, value):
        self._settings["EntryDate2"].Value = value

    @property
    def ExitDate2(self):
        return self._settings["ExitDate2"].Value

    @ExitDate2.setter
    def ExitDate2(self, value):
        self._settings["ExitDate2"].Value = value

    @property
    def Direction(self):
        return self._settings["Direction"].Value

    @Direction.setter
    def Direction(self, value):
        self._settings["Direction"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._validate_schedule()
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(earnings_trading_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entered = [False, False]; self._active_slot = -1

    def OnStarted2(self, time):
        self._validate_schedule()
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Direction not in ("Long", "Short") or self.EntryDate1 != DateTime.MaxValue and self.ExitDate1 <= self.EntryDate1 or self.EntryDate2 != DateTime.MaxValue and self.ExitDate2 <= self.EntryDate2:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(earnings_trading_strategy, self).OnStarted2(time)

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
        if not self._can_trade(): return
        date = candle.OpenTime.Date; entries = [self.EntryDate1.Date, self.EntryDate2.Date]; exits = [self.ExitDate1.Date, self.ExitDate2.Date]
        if self.Position != 0 and self._active_slot >= 0 and date >= exits[self._active_slot]: self._move_to(Decimal(0)); return
        if self.Position != 0: return
        for i in range(2):
            if self._entered[i] or date < entries[i] or date >= exits[i]: continue
            self._active_slot = i; self._move_to(self.Volume if self.Direction == "Long" else -self.Volume); break

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _enter_fill(self, subscription, trade):
        if self.Position != 0 and self._active_slot >= 0: self._entered[self._active_slot] = True

    def _validate_schedule(self):
        if self.EntryDate1 == DateTime.MaxValue and self.EntryDate2 == DateTime.MaxValue: raise InvalidOperationException("At least one explicit UTC earnings schedule is required.")
        for entry, exit_date in ((self.EntryDate1, self.ExitDate1), (self.EntryDate2, self.ExitDate2)):
            if entry != DateTime.MaxValue and (entry.Kind != DateTimeKind.Utc or exit_date.Kind != DateTimeKind.Utc or exit_date.Date <= entry.Date): raise InvalidOperationException("Configured earnings dates must be UTC and exit after entry.")

    def CreateClone(self):
        return earnings_trading_strategy()
