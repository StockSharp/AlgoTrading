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

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Configuration import Paths
from StockSharp.Algo.Indicators import *
from StockSharp.Algo import ProcessStates
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import EntitiesExtensions, Order, Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, OrderTypes, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class country_value_factor_strategy(Strategy):
    def __init__(self):
        super(country_value_factor_strategy, self).__init__()
        self._pUniverse = self.Param("Universe", Array[String]([])).SetDisplay("Universe", "Universe", "Strategy")
        self._pCapeHistoryFile = self.Param("CapeHistoryFile", None).SetDisplay("Cape History File", "Cape History File", "Strategy")
        self._pSelectionCount = self.Param("SelectionCount", 1).SetDisplay("Selection Count", "Selection Count", "Strategy")
        self._pMinTradeUsd = self.Param("MinTradeUsd", 200.0).SetDisplay("Min Trade Usd", "Min Trade Usd", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OwnTradeReceived += self._on_fill
        self._reset_state()

    @property
    def Universe(self):
        return self._pUniverse.Value

    @Universe.setter
    def Universe(self, value):
        self._pUniverse.Value = value

    @property
    def CapeHistoryFile(self):
        return self._pCapeHistoryFile.Value

    @CapeHistoryFile.setter
    def CapeHistoryFile(self, value):
        self._pCapeHistoryFile.Value = value

    @property
    def SelectionCount(self):
        return int(self._pSelectionCount.Value)

    @SelectionCount.setter
    def SelectionCount(self, value):
        self._pSelectionCount.Value = value

    @property
    def MinTradeUsd(self):
        return float(self._pMinTradeUsd.Value)

    @MinTradeUsd.setter
    def MinTradeUsd(self, value):
        self._pMinTradeUsd.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](security,self.CandleType) for security in self._resolve_inputs()]

    def _reset_state(self):
        self._trade_layers = {}

        self._basket = []
        self._latest = {}
        self._targets = {}
        self._pending = []
        self._last_basket_time = DateTime.MinValue
        self._last_month = 0
        self._caps = []

    def OnReseted(self):
        super(country_value_factor_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(country_value_factor_strategy, self).OnStarted2(time)
        self._reset_state()

        self._basket = list(self._resolve_inputs())
        if not self._basket or any(s.VolumeStep is None or s.VolumeStep <= 0 or s.MinVolume is None or s.MinVolume <= 0 or s.MaxVolume is None or s.MaxVolume <= 0 for s in self._basket):
            raise InvalidOperationException("Configured instruments need positive native volume metadata.")

        if self.Universe is None or len(self.Universe) == 0 or any(not identifier or not identifier.strip() for identifier in self.Universe) or len(set(identifier.upper() for identifier in self.Universe)) != len(self.Universe) or self.SelectionCount < 1 or self.SelectionCount > len(self.Universe):
            raise InvalidOperationException("Universe must contain distinct instrument IDs and cover SelectionCount.")
        self._load_cape()
        for security in self._basket:
            candles = self.SubscribeCandles(self.CandleType, security=security)
            area = self.CreateChartArea()
            if area is not None:
                area.Title = security.Id
                self.DrawCandles(area, candles)
                self._trade_layers[security.Id] = area.AddTrades()
            candles.Bind(lambda candle, security=security: self._process_basket_candle(security, candle)).Start()

    def _process_basket_candle(self,security,candle):
        if candle.State != CandleStates.Finished or candle.ClosePrice <= 0:
            return
        identifier = security.Id
        if identifier in self._latest and self._latest[identifier][0] >= candle.OpenTime:
            return
        self._latest[identifier] = (candle.OpenTime,candle.ClosePrice)
        if len(self._latest) != len(self._basket) or any(row[0] != candle.OpenTime for row in self._latest.values()) or self._last_basket_time >= candle.OpenTime or not self.IsFormedAndOnlineAndAllowTrading():
            return
        self._last_basket_time = candle.OpenTime
        month = candle.OpenTime.Year*100+candle.OpenTime.Month
        if self._last_month != month and self._select_targets(candle.OpenTime):
            self._last_month = month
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
        return Decimal.Multiply(Decimal.Floor(Decimal.Divide(Decimal.Divide(max(Decimal(0),budget),self._latest[security.Id][1]),step)),step)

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
            if delta == 0 or target != 0 and Decimal.Multiply(Decimal.Abs(delta),self._latest[identifier][1]) < Decimal(self.MinTradeUsd):
                continue
            if Decimal.Abs(delta) >= security.MinVolume:
                changes.append((security,delta))
        selling = any(delta < 0 for security,delta in changes)
        submissions = []
        for security,delta in changes:
            if selling and delta >= 0:
                continue
            step = security.VolumeStep
            quantity = Decimal.Multiply(Decimal.Floor(Decimal.Divide(min(Decimal.Abs(delta),security.MaxVolume),step)),step)
            if quantity < security.MinVolume:
                continue
            order = Order()
            order.Security,order.Portfolio,order.Type = security,self.Portfolio,OrderTypes.Market
            order.Side = Sides.Buy if delta > 0 else Sides.Sell
            order.Volume = quantity
            submissions.append(order)
        self._pending.extend(submissions)
        for order in submissions:
            self.RegisterOrder(order)

    def _input_ids(self):
        return list(self.Universe) if self.Universe is not None else []

    def _load_cape(self):
        if not self.CapeHistoryFile or not File.Exists(self.CapeHistoryFile):
            raise InvalidOperationException("CapeHistoryFile is required; CAPE cannot be derived from OHLC.")
        lines = list(File.ReadAllLines(self.CapeHistoryFile))
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,Cape":
            raise InvalidOperationException("CapeHistoryFile requires PublishedAt,SecurityId,Cape.")
        keys = set()
        for line in lines[1:]:
            row = [cell.strip() for cell in line.split(",")]
            if len(row) != 3:
                raise InvalidOperationException("CapeHistoryFile contains an invalid row.")
            try:
                time = DateTime.ParseExact(row[0],"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)
                cape = Decimal.Parse(row[2],NumberStyles.Float,CultureInfo.InvariantCulture)
            except:
                raise InvalidOperationException("CapeHistoryFile contains an invalid published CAPE value.")
            key = (time.Ticks,row[1].upper())
            if time.Kind != DateTimeKind.Utc or not row[1] or cape <= 0 or key in keys:
                raise InvalidOperationException("CapeHistoryFile contains an invalid or duplicate published CAPE value.")
            keys.add(key)
            self._caps.append((time,row[1],cape))

    def _select_targets(self,time):
        eligible = []
        for security in self._basket:
            rows = [row for row in self._caps if row[1].upper() == security.Id.upper() and row[0] <= time]
            if rows:
                latest = max(rows,key=lambda row:row[0].Ticks)
                eligible.append((security,latest[2]))
        if len(eligible) < self.SelectionCount:
            return False
        selected = set(item[0].Id for item in sorted(eligible,key=lambda item:(item[1],item[0].Id))[:self.SelectionCount])
        budget = Decimal.Divide(max(self.Portfolio.CurrentValue or Decimal(0),Decimal(0)),Decimal(self.SelectionCount))
        for security in self._basket:
            self._targets[security.Id] = self._units(security,budget) if security.Id in selected else Decimal(0)
        return True

    def CreateClone(self):
        return country_value_factor_strategy()
