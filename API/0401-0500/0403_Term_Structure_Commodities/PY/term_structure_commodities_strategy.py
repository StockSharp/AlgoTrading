import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")
clr.AddReference("StockSharp.Configuration")

from System import Array, String, Int32, DateTimeKind, DayOfWeek, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Configuration import Paths
from StockSharp.Algo.Indicators import *
from StockSharp.Algo import ProcessStates
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import EntitiesExtensions, Order, Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, OrderTypes, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class term_structure_commodities_strategy(Strategy):
    def __init__(self):
        super(term_structure_commodities_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pCurves = self.Param("Curves", Array[String]([])).SetDisplay("Curves", "Curves", "Strategy")
        self._pK = self.Param("K", 1).SetDisplay("K", "K", "Strategy")
        self._pRollDays = self.Param("RollDays", 5).SetDisplay("Roll Days", "Roll Days", "Strategy")
        self._pCapital = self.Param("Capital", 10000.0).SetDisplay("Capital", "Capital", "Strategy")
        self._pMinTradeUsd = self.Param("MinTradeUsd", 200.0).SetDisplay("Min Trade Usd", "Min Trade Usd", "Strategy")


        self.OwnTradeReceived += self._on_fill

        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def Curves(self):
        return self._pCurves.Value

    @Curves.setter
    def Curves(self, value):
        self._pCurves.Value = value

    @property
    def K(self):
        return int(self._pK.Value)

    @K.setter
    def K(self, value):
        self._pK.Value = value

    @property
    def RollDays(self):
        return int(self._pRollDays.Value)

    @RollDays.setter
    def RollDays(self, value):
        self._pRollDays.Value = value

    @property
    def Capital(self):
        return float(self._pCapital.Value)

    @Capital.setter
    def Capital(self, value):
        self._pCapital.Value = value

    @property
    def MinTradeUsd(self):
        return float(self._pMinTradeUsd.Value)

    @MinTradeUsd.setter
    def MinTradeUsd(self, value):
        self._pMinTradeUsd.Value = value

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](security,self.CandleType) for security in self._resolve_inputs()]

    def _reset_state(self):
        self._trade_layers = {}


        self._basket,self._latest,self._history,self._targets,self._pending = [],{},{},{},[]
        self._last_basket_time,self._last_period = DateTime.MinValue,0

        self._curves = []

    def OnReseted(self):
        super(term_structure_commodities_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(term_structure_commodities_strategy, self).OnStarted2(time)
        self._reset_state()


        if self.Capital <= 0 or self.MinTradeUsd < 0:
            raise InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.")
        self._basket = list(self._resolve_inputs())
        if not self._basket or any(s.VolumeStep is None or s.VolumeStep <= 0 or s.MinVolume is None or s.MinVolume <= 0 or s.MaxVolume is None or s.MaxVolume <= 0 for s in self._basket):
            raise InvalidOperationException("Configured instruments need positive native volume metadata.")
        for security in self._basket:
            self._history[security.Id] = {}

        if self.Curves is None or len(self.Curves) == 0 or self.K < 1 or self.RollDays < 0:
            raise InvalidOperationException("Curves, a positive K and a nonnegative RollDays are required.")
        used = set()
        for curve in self.Curves:
            ids = [identifier.strip() for identifier in curve.split("|")] if curve else []
            if len(ids) != 2 or any(not identifier for identifier in ids) or ids[0].upper() in used or ids[0].upper() == ids[1].upper():
                raise InvalidOperationException("Each curve must name a distinct front and a separate deferred instrument.")
            used.add(ids[0].upper())
            front = next(s for s in self._basket if s.Id.upper() == ids[0].upper())
            deferred = next(s for s in self._basket if s.Id.upper() == ids[1].upper())
            if front.ExpiryDate is None or deferred.ExpiryDate is None or deferred.ExpiryDate <= front.ExpiryDate:
                raise InvalidOperationException("Each curve needs ordered native expiration dates.")
            self._curves.append((front,deferred))
        for security in self._basket:
            candles = self.SubscribeCandles(self.CandleType, security=security)
            area = self.CreateChartArea()
            if area is not None:
                area.Title = security.Id
                self.DrawCandles(area, candles)
                self._trade_layers[security.Id] = area.AddTrades()
            candles.Bind(lambda candle, security=security: self._process_basket_candle(security, candle)).Start()
            self.Subscribe(Subscription(DataType.Level1,security))


    def _process_basket_candle(self,security,candle):
        if candle.State != CandleStates.Finished or candle.ClosePrice <= 0:
            return
        identifier = security.Id
        if identifier in self._latest and self._latest[identifier][0] >= candle.OpenTime:
            return
        self._latest[identifier] = (candle.OpenTime,candle.CloseTime,candle.OpenPrice,candle.ClosePrice)
        self._history[identifier][candle.OpenTime.Date] = candle.ClosePrice
        if len(self._latest) != len(self._basket) or any(row[0] != candle.OpenTime for row in self._latest.values()) or self._last_basket_time >= candle.OpenTime or not self.IsFormedAndOnlineAndAllowTrading():
            return
        self._last_basket_time = candle.OpenTime
        cutoff = min(row[1] for row in self._latest.values())

        for front,deferred in self._curves:
            target = self._targets.get(front.Id,Decimal(0))
            if target == 0:
                continue
            expiring = candle.OpenTime.Date >= front.ExpiryDate.Date.AddDays(-self.RollDays)
            price_difference = Decimal.Subtract(self._latest[front.Id][3],self._latest[deferred.Id][3])
            carry_sign = Math.Sign(price_difference)
            if expiring or Math.Sign(target) != carry_sign:
                self._last_period = 0
                if expiring:
                    self._targets[front.Id] = Decimal(0)
        period = candle.OpenTime.Year*100+candle.OpenTime.Month
        if self._last_period != period and self._select_targets(candle.OpenTime,cutoff):
            self._last_period = period
        self._reconcile()

    def _resolve_inputs(self):
        result,seen = [],set()
        for identifier in self._input_ids():
            if not identifier or identifier.upper() in seen:
                continue
            seen.add(identifier.upper())
            security = self.Security if self.Security is not None and self.Security.Id.upper() == identifier.upper() else (None if self.Connector is None else EntitiesExtensions.LookupById(self,identifier))
            if security is None:
                security = Security()
                security.Id = identifier
            result.append(security)
        return result

    def _units(self,security,budget):
        step = security.VolumeStep
        return Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Divide(max(Decimal(0),Decimal(budget)),self._latest[security.Id][3]),step)),step)

    def _on_fill(self, subscription, trade):
        layer = self._trade_layers.get(trade.Order.Security.Id)
        if layer is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(trade.Trade.ServerTime).Add(layer, trade)
            chart.Draw(data)
        self._reconcile()

    def _reconcile(self):
        if self.ProcessState != ProcessStates.Started or not self.IsFormedAndOnlineAndAllowTrading() or any(order.State not in (OrderStates.Done,OrderStates.Failed) for order in self._pending):
            return
        self._pending = []
        changes = []
        for security in self._basket:
            identifier = security.Id
            if identifier not in self._targets or identifier not in self._latest:
                continue
            target = self._targets[identifier]
            position = self.GetPositionValue(security,self.Portfolio) or Decimal(0)
            delta = Decimal.Subtract(target,position)
            if delta == 0 or target != 0 and Decimal.Multiply(Decimal.Abs(delta),self._latest[identifier][3]) < Decimal(self.MinTradeUsd):
                continue
            if Decimal.Abs(delta) >= security.MinVolume:
                changes.append((security,delta))
        selling = any(delta < 0 for security,delta in changes)
        submissions = []
        for security,delta in changes:
            if selling and delta >= 0:
                continue
            quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(min(Decimal.Abs(delta),security.MaxVolume),security.VolumeStep)),security.VolumeStep)
            if quantity < security.MinVolume:
                continue
            order = Order()
            order.Security,order.Portfolio,order.Type = security,self.Portfolio,OrderTypes.Market
            order.Side,order.Volume = Sides.Buy if delta > 0 else Sides.Sell,quantity
            submissions.append(order)
        self._pending.extend(submissions)
        for order in submissions:
            self.RegisterOrder(order)


    def _input_ids(self):
        return [identifier.strip() for curve in list(self.Curves or []) if curve for identifier in curve.split("|")]

    def _select_targets(self,time,cutoff):
        for security in self._basket:
            self._targets[security.Id] = Decimal(0)
        ranked = []
        for front,deferred in self._curves:
            if time.Date >= front.ExpiryDate.Date.AddDays(-self.RollDays):
                continue
            carry = Math.Log(float(self._latest[front.Id][3])/float(self._latest[deferred.Id][3]))*365.0/(deferred.ExpiryDate-front.ExpiryDate).TotalDays
            ranked.append((front,carry))
        ranked.sort(key=lambda row:(-row[1],row[0].Id))
        budget = Decimal.Divide(Decimal(self.Capital),Decimal(2*self.K))
        for front,carry in [row for row in ranked if row[1] > 0][:self.K]:
            self._targets[front.Id] = self._units(front,budget)
        for front,carry in [row for row in reversed(ranked) if row[1] < 0][:self.K]:
            self._targets[front.Id] = Decimal.Negate(self._units(front,budget))
        return True

    def CreateClone(self):
        return term_structure_commodities_strategy()
