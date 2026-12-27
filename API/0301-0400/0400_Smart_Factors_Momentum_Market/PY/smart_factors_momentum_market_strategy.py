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


class smart_factors_momentum_market_strategy(Strategy):
    def __init__(self):
        super(smart_factors_momentum_market_strategy, self).__init__()
        self._pFastPeriod = self.Param("FastPeriod", 8).SetDisplay("Fast Period", "Fast Period", "Strategy")
        self._pSlowPeriod = self.Param("SlowPeriod", 24).SetDisplay("Slow Period", "Slow Period", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pFactorUniverse = self.Param("FactorUniverse", Array[String]([])).SetDisplay("Factor Universe", "Factor Universe", "Strategy")
        self._pCapital = self.Param("Capital", 10000.0).SetDisplay("Capital", "Capital", "Strategy")
        self._pMinTradeUsd = self.Param("MinTradeUsd", 200.0).SetDisplay("Min Trade Usd", "Min Trade Usd", "Strategy")


        self.OwnTradeReceived += self._on_fill

        self._reset_state()

    @property
    def FastPeriod(self):
        return int(self._pFastPeriod.Value)

    @FastPeriod.setter
    def FastPeriod(self, value):
        self._pFastPeriod.Value = value

    @property
    def SlowPeriod(self):
        return int(self._pSlowPeriod.Value)

    @SlowPeriod.setter
    def SlowPeriod(self, value):
        self._pSlowPeriod.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def FactorUniverse(self):
        return self._pFactorUniverse.Value

    @FactorUniverse.setter
    def FactorUniverse(self, value):
        self._pFactorUniverse.Value = value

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


    def OnReseted(self):
        super(smart_factors_momentum_market_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(smart_factors_momentum_market_strategy, self).OnStarted2(time)
        self._reset_state()


        if self.Capital <= 0 or self.MinTradeUsd < 0:
            raise InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.")
        self._basket = list(self._resolve_inputs())
        if not self._basket or any(s.VolumeStep is None or s.VolumeStep <= 0 or s.MinVolume is None or s.MinVolume <= 0 or s.MaxVolume is None or s.MaxVolume <= 0 for s in self._basket):
            raise InvalidOperationException("Configured instruments need positive native volume metadata.")
        for security in self._basket:
            self._history[security.Id] = {}

        if self.FactorUniverse is None or len(self.FactorUniverse) == 0 or any(not identifier or not identifier.strip() for identifier in self.FactorUniverse) or len(set(identifier.upper() for identifier in self.FactorUniverse)) != len(self.FactorUniverse) or any(identifier.upper() == self.Security.Id.upper() for identifier in self.FactorUniverse):
            raise InvalidOperationException("FactorUniverse must name distinct instruments separate from the market.")
        if self.FastPeriod < 1 or self.SlowPeriod < 1:
            raise InvalidOperationException("Positive momentum lengths are required.")
        if self.FastPeriod < 1 or self.SlowPeriod < 1:
            raise InvalidOperationException("Positive complete lookback windows are required.")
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
        period = candle.OpenTime.Year*1000+candle.OpenTime.DayOfYear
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
        return ([self.Security.Id] if self.Security is not None else [])+list(self.FactorUniverse or [])

    def _score(self,security,time,cutoff):
        closes = [float(value) for day,value in sorted(self._history[security.Id].items()) if day < time.Date]
        length = self.SlowPeriod if security.Id == self.Security.Id else self.FastPeriod
        if len(closes) <= max(self.FastPeriod,self.SlowPeriod):
            return None
        score = closes[-1]/closes[-length-1]-1.0
        return score

    def _select_targets(self,time,cutoff):
        scores = []
        for security in self._basket:
            score = self._score(security,time,cutoff)
            if score is None:
                return False
            scores.append((security,score))
        for security in self._basket:
            self._targets[security.Id] = Decimal(0)
        ranked = sorted(scores,key=lambda row:(-row[1],row[0].Id))

        factors = [row[1] for row in scores if row[0].Id != self.Security.Id]
        market = next(row[1] for row in scores if row[0].Id == self.Security.Id)
        self._targets[self.Security.Id] = self._units(self.Security,Decimal(self.Capital)) if market > 0 and sum(factors)/len(factors) > 0 else Decimal(0)
        return True

    def CreateClone(self):
        return smart_factors_momentum_market_strategy()
