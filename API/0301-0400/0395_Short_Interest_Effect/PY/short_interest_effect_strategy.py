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


class short_interest_effect_strategy(Strategy):
    def __init__(self):
        super(short_interest_effect_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pUniverse = self.Param("Universe", Array[String]([])).SetDisplay("Universe", "Universe", "Strategy")
        self._pK = self.Param("K", 1).SetDisplay("K", "K", "Strategy")
        self._pFactorHistoryFile = self.Param("FactorHistoryFile", None).SetDisplay("Factor History File", "Factor History File", "Strategy")
        self._pMaxAge = self.Param("MaxAge", TimeSpan.FromDays(120)).SetDisplay("Max Age", "Max Age", "Strategy")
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
    def Universe(self):
        return self._pUniverse.Value

    @Universe.setter
    def Universe(self, value):
        self._pUniverse.Value = value

    @property
    def K(self):
        return int(self._pK.Value)

    @K.setter
    def K(self, value):
        self._pK.Value = value

    @property
    def FactorHistoryFile(self):
        return self._pFactorHistoryFile.Value

    @FactorHistoryFile.setter
    def FactorHistoryFile(self, value):
        self._pFactorHistoryFile.Value = value

    @property
    def MaxAge(self):
        return self._pMaxAge.Value

    @MaxAge.setter
    def MaxAge(self, value):
        self._pMaxAge.Value = value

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

        self._factors = []

    def OnReseted(self):
        super(short_interest_effect_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(short_interest_effect_strategy, self).OnStarted2(time)
        self._reset_state()


        if self.Capital <= 0 or self.MinTradeUsd < 0:
            raise InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.")
        self._basket = list(self._resolve_inputs())
        if not self._basket or any(s.VolumeStep is None or s.VolumeStep <= 0 or s.MinVolume is None or s.MinVolume <= 0 or s.MaxVolume is None or s.MaxVolume <= 0 for s in self._basket):
            raise InvalidOperationException("Configured instruments need positive native volume metadata.")
        for security in self._basket:
            self._history[security.Id] = {}

        if self.Universe is None or len(self.Universe) < 1 or any(not identifier or not identifier.strip() for identifier in self.Universe) or len(set(identifier.upper() for identifier in self.Universe)) != len(self.Universe):
            raise InvalidOperationException("Universe must contain distinct instrument IDs.")
        if self.MaxAge <= TimeSpan.Zero or not self.FactorHistoryFile or not File.Exists(self.FactorHistoryFile):
            raise InvalidOperationException("FactorHistoryFile and a positive MaxAge are required.")
        lines = list(File.ReadAllLines(self.FactorHistoryFile))
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,SharesShort,AverageDailyVolume":
            raise InvalidOperationException("FactorHistoryFile has an invalid header or no observations.")
        keys = set()
        for line in lines[1:]:
            row = [cell.strip() for cell in line.split(",")]
            if len(row) != 4:
                raise InvalidOperationException("FactorHistoryFile contains an invalid row.")
            try:
                published = DateTime.ParseExact(row[0],"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)
                values = [Decimal.Parse(cell,NumberStyles.Float,CultureInfo.InvariantCulture) for cell in row[2:]]
            except:
                raise InvalidOperationException("FactorHistoryFile contains an invalid timestamp or factor.")
            key = (published.Ticks,row[1].upper())
            if published.Kind != DateTimeKind.Utc or not row[1] or key in keys or values[0] < 0 or values[1] <= 0:
                raise InvalidOperationException("FactorHistoryFile contains an invalid or duplicate published factor.")
            keys.add(key)
            self._factors.append((published,row[1],values))
        if self.K < 1 or len(self._basket) < 2*self.K:
            raise InvalidOperationException("The universe must cover two distinct ranked sides.")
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
        return list(self.Universe) if self.Universe is not None else []

    def _read_factor(self,security,cutoff):
        rows = [row for row in self._factors if row[1].upper() == security.Id.upper() and row[0] <= cutoff]
        if not rows:
            return None
        latest = max(rows,key=lambda row:row[0].Ticks)
        return latest[2] if cutoff-latest[0] <= self.MaxAge else None

    def _score(self,security,time,cutoff):
        closes = [float(value) for day,value in sorted(self._history[security.Id].items()) if day < time.Date]
        values = self._read_factor(security,cutoff)
        if values is None:
            return None
        score = -float(values[0])/float(values[1])
        return score

    def _select_targets(self,time,cutoff):
        scores = []
        for security in self._basket:
            score = self._score(security,time,cutoff)
            if score is None:
                for instrument in self._basket:
                    self._targets[instrument.Id] = Decimal(0)
                return False
            scores.append((security,score))
        for security in self._basket:
            self._targets[security.Id] = Decimal(0)
        ranked = sorted(scores,key=lambda row:(-row[1],row[0].Id))

        if ranked[0][1] == ranked[-1][1]:
            return True
        count = self.K
        budget = Decimal.Divide(Decimal(self.Capital),Decimal(2*count))
        for security,score in ranked[:count]:
            self._targets[security.Id] = self._units(security,budget)
        for security,score in ranked[-count:]:
            self._targets[security.Id] = Decimal.Negate(self._units(security,budget))
        return True

    def CreateClone(self):
        return short_interest_effect_strategy()
