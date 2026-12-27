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


class pairs_trading_stocks_strategy(Strategy):
    def __init__(self):
        super(pairs_trading_stocks_strategy, self).__init__()
        self._pSecurity2Id = self.Param("Security2Id", Paths.HistoryDefaultSecurity2).SetDisplay("Security2Id", "Security2Id", "Strategy")
        self._pWindowLength = self.Param("WindowLength", 20).SetDisplay("Window Length", "Window Length", "Strategy")
        self._pEntryThreshold = self.Param("EntryThreshold", 1.2).SetDisplay("Entry Threshold", "Entry Threshold", "Strategy")
        self._pExitThreshold = self.Param("ExitThreshold", 0.3).SetDisplay("Exit Threshold", "Exit Threshold", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 6).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopLoss = self.Param("StopLoss", 3.0).SetDisplay("Stop Loss", "Stop Loss", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromHours(4))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pPairs = self.Param("Pairs", Array[String]([])).SetDisplay("Pairs", "Pairs", "Strategy")
        self._pCapital = self.Param("Capital", 10000.0).SetDisplay("Capital", "Capital", "Strategy")
        self._pMinTradeUsd = self.Param("MinTradeUsd", 200.0).SetDisplay("Min Trade Usd", "Min Trade Usd", "Strategy")


        self.OwnTradeReceived += self._on_fill

        self.OwnTradeReceived += self._record_pair_fill
        self._reset_state()

    @property
    def Security2Id(self):
        return self._pSecurity2Id.Value

    @Security2Id.setter
    def Security2Id(self, value):
        self._pSecurity2Id.Value = value

    @property
    def WindowLength(self):
        return int(self._pWindowLength.Value)

    @WindowLength.setter
    def WindowLength(self, value):
        self._pWindowLength.Value = value

    @property
    def EntryThreshold(self):
        return float(self._pEntryThreshold.Value)

    @EntryThreshold.setter
    def EntryThreshold(self, value):
        self._pEntryThreshold.Value = value

    @property
    def ExitThreshold(self):
        return float(self._pExitThreshold.Value)

    @ExitThreshold.setter
    def ExitThreshold(self, value):
        self._pExitThreshold.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def StopLoss(self):
        return float(self._pStopLoss.Value)

    @StopLoss.setter
    def StopLoss(self, value):
        self._pStopLoss.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def Pairs(self):
        return self._pPairs.Value

    @Pairs.setter
    def Pairs(self, value):
        self._pPairs.Value = value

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

        self._pairs,self._entry_prices,self._filled = [],{},{}

    def OnReseted(self):
        super(pairs_trading_stocks_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(pairs_trading_stocks_strategy, self).OnStarted2(time)
        self._reset_state()


        if self.Capital <= 0 or self.MinTradeUsd < 0:
            raise InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.")
        self._basket = list(self._resolve_inputs())
        if not self._basket or any(s.VolumeStep is None or s.VolumeStep <= 0 or s.MinVolume is None or s.MinVolume <= 0 or s.MaxVolume is None or s.MaxVolume <= 0 for s in self._basket):
            raise InvalidOperationException("Configured instruments need positive native volume metadata.")
        for security in self._basket:
            self._history[security.Id] = {}

        if self.WindowLength < 2 or self.EntryThreshold <= self.ExitThreshold or self.ExitThreshold < 0 or self.CooldownBars < 0 or self.StopLoss < 0:
            raise InvalidOperationException("Complete ratio windows, ordered thresholds and nonnegative risk controls are required.")
        used = set()
        for ids in self._pair_ids():
            if len(ids) != 2 or any(not identifier for identifier in ids) or any(identifier.upper() in used for identifier in ids) or ids[0].upper() == ids[1].upper():
                raise InvalidOperationException("Pairs must contain two distinct, nonoverlapping instrument IDs.")
            used.update(identifier.upper() for identifier in ids)
            first = next(s for s in self._basket if s.Id.upper() == ids[0].upper())
            second = next(s for s in self._basket if s.Id.upper() == ids[1].upper())
            self._pairs.append({"first":first,"second":second,"ratios":[],"cooldown":0})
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
        self._update_pairs()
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


    def _pair_ids(self):
        if self.Pairs is not None and len(self.Pairs) > 0:
            return [[identifier.strip() for identifier in pair.split("|")] if pair else [] for pair in self.Pairs]
        return [[self.Security.Id if self.Security is not None else None,self.Security2Id]]

    def _input_ids(self):
        return [identifier for ids in self._pair_ids() for identifier in ids]

    def _record_pair_fill(self,subscription,trade):
        identifier = trade.Order.Security.Id
        old = self._filled.get(identifier,0.0)
        quantity,price = float(trade.Trade.TradeVolume),float(trade.Trade.TradePrice)
        signed = quantity if trade.Order.Side == Sides.Buy else -quantity
        if old == 0 or (old+signed > 0)-(old+signed < 0) != (old > 0)-(old < 0):
            self._entry_prices[identifier] = price
        elif (signed > 0) == (old > 0):
            self._entry_prices[identifier] = (self._entry_prices[identifier]*abs(old)+price*quantity)/(abs(old)+quantity)
        self._filled[identifier] = old+signed

    def _update_pairs(self):
        for pair in self._pairs:
            first,second = pair["first"],pair["second"]
            ratios = (pair["ratios"]+[float(self._latest[first.Id][3])/float(self._latest[second.Id][3])])[-self.WindowLength:]
            pair["ratios"] = ratios
            if len(ratios) < self.WindowLength:
                continue
            mean = sum(ratios)/len(ratios)
            deviation = Math.Sqrt(sum((value-mean)**2 for value in ratios)/len(ratios))
            z = 0.0 if deviation == 0 else (ratios[-1]-mean)/deviation
            cooling = pair["cooldown"] > 0
            if cooling:
                pair["cooldown"] -= 1
            if any(order.State not in (OrderStates.Done,OrderStates.Failed) for order in self._pending):
                continue
            one = self.GetPositionValue(first,self.Portfolio) or Decimal(0)
            two = self.GetPositionValue(second,self.Portfolio) or Decimal(0)
            if one != 0 or two != 0:
                legs = ((first,float(one)),(second,float(two)))
                profit = sum(position*(float(self._latest[security.Id][3])-self._entry_prices.get(security.Id,0.0)) for security,position in legs)
                gross = sum(abs(position)*self._entry_prices.get(security.Id,0.0) for security,position in legs)
                stopped = self.StopLoss > 0 and gross > 0 and profit <= -gross*self.StopLoss/100.0
                if stopped or one > 0 and z >= -self.ExitThreshold or one < 0 and z <= self.ExitThreshold:
                    self._targets[first.Id],self._targets[second.Id] = Decimal(0),Decimal(0)
                    pair["cooldown"] = self.CooldownBars
            elif not cooling and abs(z) >= self.EntryThreshold:
                budget = Decimal.Divide(Decimal(self.Capital),Decimal(2*len(self._pairs)))
                first_units,second_units = self._units(first,budget),self._units(second,budget)
                if Decimal.Multiply(first_units,self._latest[first.Id][3]) < Decimal(self.MinTradeUsd) or Decimal.Multiply(second_units,self._latest[second.Id][3]) < Decimal(self.MinTradeUsd) or first_units < first.MinVolume or second_units < second.MinVolume:
                    continue
                self._targets[first.Id] = first_units if z < 0 else Decimal.Negate(first_units)
                self._targets[second.Id] = Decimal.Negate(second_units) if z < 0 else second_units
                pair["cooldown"] = self.CooldownBars

    def CreateClone(self):
        return pairs_trading_stocks_strategy()
