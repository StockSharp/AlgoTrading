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
from StockSharp.Messages import Extensions as MessageExtensions

class dual_momentum_strategy(Strategy):
    """Dual Momentum trading rules."""

    def __init__(self):
        super(dual_momentum_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(30))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Period"] = self.Param("Period", 12).SetDisplay("Period", "Period calculation length.", "Parameters")
        self._settings["SafeSecurity"] = self.Param[Security]("SafeSecurity", None).SetDisplay("SafeSecurity", "Required external published input; no price proxy is selected automatically.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._latest = {}
        self._risky_position = self._safe_position = Decimal(0)
        self.OwnTradeReceived += self._track_rotation
        self._windows = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def Period(self):
        return self._settings["Period"].Value

    @Period.setter
    def Period(self, value):
        self._settings["Period"].Value = value

    @property
    def SafeSecurity(self):
        return self._settings["SafeSecurity"].Value

    @SafeSecurity.setter
    def SafeSecurity(self, value):
        self._settings["SafeSecurity"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        self._require_input()
        return [ValueTuple[Security, DataType](self.Security, self.CandleType), ValueTuple[Security, DataType](self.SafeSecurity, self.CandleType)]

    def OnReseted(self):
        super(dual_momentum_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._latest = {}
        self._risky_position = self._safe_position = Decimal(0)
        self._windows = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.Period < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(dual_momentum_strategy, self).OnStarted2(time)

        self._require_input()
        self.SubscribeCandles(self.CandleType, True, self.SafeSecurity).Bind(self._process).Start()
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or (candle.SecurityId in self._latest and candle.OpenTime <= self._latest[candle.SecurityId].OpenTime): return
        self._latest[candle.SecurityId] = candle
        primary = self._latest.get(MessageExtensions.ToSecurityId(self.Security.Id, None)); external = self._latest.get(MessageExtensions.ToSecurityId(self.SafeSecurity.Id, None))
        if primary is None or external is None or primary.OpenTime != external.OpenTime or primary.OpenTime <= self._last_time: return
        self._last_time = primary.OpenTime
        risky = self._window("risky", primary.ClosePrice, self.Period + 1); safe = self._window("safe", external.ClosePrice, self.Period + 1)
        if len(risky) < self.Period + 1 or risky[0] <= 0 or safe[0] <= 0 or not self._can_trade(): return
        risky_momentum = primary.ClosePrice / risky[0] - Decimal(1); safe_momentum = external.ClosePrice / safe[0] - Decimal(1); choose_risky = risky_momentum > 0 and risky_momentum > safe_momentum
        if choose_risky and self._safe_position > 0: self.SellMarket(self._safe_position, self.SafeSecurity)
        elif not choose_risky and self._risky_position > 0: self.SellMarket(self._risky_position, self.Security)
        elif choose_risky and self._risky_position == 0 and self._safe_position == 0: self.BuyMarket(self.Volume, self.Security)
        elif not choose_risky and self._safe_position == 0 and self._risky_position == 0: self.BuyMarket(self.Volume, self.SafeSecurity)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _track_rotation(self, subscription, trade):
        delta = trade.Trade.TradeVolume * (1 if trade.Order.Side == Sides.Buy else -1)
        if trade.Order.Security.Id == self.Security.Id: self._risky_position += delta
        elif trade.Order.Security.Id == self.SafeSecurity.Id: self._safe_position += delta

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _require_input(self):
        if self.SafeSecurity is None or self.Security is None or not self.SafeSecurity.Id or self.SafeSecurity.Id.upper() == self.Security.Id.upper(): raise InvalidOperationException("A distinct external published input security is required.")

    def CreateClone(self):
        return dual_momentum_strategy()
