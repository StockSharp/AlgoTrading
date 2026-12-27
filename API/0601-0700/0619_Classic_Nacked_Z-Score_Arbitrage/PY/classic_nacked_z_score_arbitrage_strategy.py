import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides, OrderTypes
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Order
from StockSharp.Messages import Extensions as MessageExtensions

class classic_nacked_z_score_arbitrage_strategy(Strategy):
    """Classic Nacked Z-Score Arbitrage Strategy"""

    def __init__(self):
        super(classic_nacked_z_score_arbitrage_strategy, self).__init__()
        self._settings = {}
        self._settings["LookbackPeriod"] = self.Param("LookbackPeriod", 20).SetDisplay("LookbackPeriod", "Synchronized raw-price spread window.", "Parameters")
        self._settings["ZScoreThreshold"] = self.Param("ZScoreThreshold", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("ZScoreThreshold", "Absolute entry Z-score.", "Parameters")
        self._settings["SecondSecurity"] = self.Param[Security]("SecondSecurity", None).SetDisplay("SecondSecurity", "Required second security with a different ID.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._trade_layers = {}
        self._latest = {}
        self._positions = {}
        self._spreads = []
        self._pending = []
        self._last_pair_time = DateTime.MinValue
        self.OrderRegistering += self._remember_order
        self.OwnTradeReceived += self._on_fill

    @property
    def LookbackPeriod(self):
        return self._settings["LookbackPeriod"].Value

    @LookbackPeriod.setter
    def LookbackPeriod(self, value):
        self._settings["LookbackPeriod"].Value = value

    @property
    def ZScoreThreshold(self):
        return self._settings["ZScoreThreshold"].Value

    @ZScoreThreshold.setter
    def ZScoreThreshold(self, value):
        self._settings["ZScoreThreshold"].Value = value

    @property
    def SecondSecurity(self):
        return self._settings["SecondSecurity"].Value

    @SecondSecurity.setter
    def SecondSecurity(self, value):
        self._settings["SecondSecurity"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending.append(order)

    def _on_fill(self, subscription, trade):
        layer = self._trade_layers.get(trade.Order.Security.Id)
        if layer is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            StockSharp.Charting.IChartExtensions.Add(data.Group(trade.Trade.ServerTime), layer, trade)
            chart.Draw(data)
        key = trade.Order.Security.Id.upper()
        self._positions[key] = self._positions.get(key, Decimal(0)) + (Decimal(1) if trade.Order.Side == Sides.Buy else Decimal(-1)) * trade.Trade.TradeVolume

    def GetWorkingSecurities(self):
        if self.SecondSecurity is None or self.SecondSecurity.Id.upper() == self.Security.Id.upper():
            raise InvalidOperationException("SecondSecurity must be configured with a distinct security ID.")
        return [(self.Security, self.CandleType), (self.SecondSecurity, self.CandleType)]

    def OnReseted(self):
        super(classic_nacked_z_score_arbitrage_strategy, self).OnReseted()
        self._trade_layers = {}
        self._latest = {}; self._positions = {}; self._spreads = []; self._pending = []; self._last_pair_time = DateTime.MinValue

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.LookbackPeriod < 2 or self.ZScoreThreshold <= 0 or self.Volume <= 0:
            raise InvalidOperationException("A positive candle interval, spread window, threshold and volume are required.")
        legs = self.GetWorkingSecurities()
        for security, data_type in legs:
            step, minimum, maximum = security.VolumeStep, security.MinVolume, security.MaxVolume
            if (step is not None and (step <= 0 or self.Volume % step != 0)) or (minimum is not None and self.Volume < minimum) or (maximum is not None and self.Volume > maximum):
                raise InvalidOperationException("Volume must satisfy both securities' volume grids and bounds.")
        super(classic_nacked_z_score_arbitrage_strategy, self).OnStarted2(time)
        self._trade_layers.clear()
        for security, data_type in legs: self._subscribe(security)

    def _subscribe(self, security):
        candles = self.SubscribeCandles(self.CandleType, True, security)
        area = self.CreateChartArea()
        if area is not None:
            area.Title = security.Id
            self.DrawCandles(area, candles)
            self._trade_layers[security.Id] = area.AddTrades()
        candles.Bind(lambda c: self._process_leg(security, c)).Start()

    def GetLegPosition(self, security):
        return self._positions.get(security.Id.upper(), Decimal(0))

    def _process_leg(self, security, candle):
        key = security.Id.upper()
        if candle.State != CandleStates.Finished or candle.SecurityId != MessageExtensions.ToSecurityId(security.Id, None) or (key in self._latest and candle.OpenTime <= self._latest[key].OpenTime): return
        self._latest[key] = candle
        first = self._latest.get(self.Security.Id.upper()); second = self._latest.get(self.SecondSecurity.Id.upper())
        if first is None or second is None or first.OpenTime != second.OpenTime or first.OpenTime <= self._last_pair_time: return
        self._last_pair_time = first.OpenTime; self._spreads.append(first.ClosePrice - second.ClosePrice)
        if len(self._spreads) > self.LookbackPeriod: self._spreads.pop(0)
        self._pending = [o for o in self._pending if o.State not in (OrderStates.Done, OrderStates.Failed)]
        if len(self._spreads) != self.LookbackPeriod or len(self._pending) or not self.IsFormedAndOnlineAndAllowTrading(): return
        mean = sum(self._spreads, Decimal(0)) / Decimal(len(self._spreads))
        variance = sum(((v - mean) * (v - mean) for v in self._spreads), Decimal(0)) / Decimal(len(self._spreads))
        sd = Decimal(Math.Sqrt(float(variance))); z = (self._spreads[-1] - mean) / sd if sd > 0 else Decimal(0)
        held = self.GetLegPosition(self.Security)
        if (held > 0 and z >= 0) or (held < 0 and z <= 0): self._move_pair(Decimal(0)); return
        if held != 0 or self.GetLegPosition(self.SecondSecurity) != 0: return
        if z > self.ZScoreThreshold: self._move_pair(-self.Volume)
        elif z < -self.ZScoreThreshold: self._move_pair(self.Volume)

    def _move_pair(self, first_target):
        for security, target in [(self.Security, first_target), (self.SecondSecurity, -first_target)]:
            delta = target - self.GetLegPosition(security)
            if delta == 0: continue
            order = Order(); order.Security = security; order.Portfolio = self.Portfolio
            order.Side = Sides.Buy if delta > 0 else Sides.Sell; order.Volume = Math.Abs(delta); order.Type = OrderTypes.Market
            self.RegisterOrder(order)

    def CreateClone(self):
        return classic_nacked_z_score_arbitrage_strategy()
