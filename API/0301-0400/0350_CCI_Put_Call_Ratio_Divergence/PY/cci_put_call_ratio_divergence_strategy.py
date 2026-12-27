import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class cci_put_call_ratio_divergence_strategy(Strategy):
    def __init__(self):
        super(cci_put_call_ratio_divergence_strategy, self).__init__()
        self._pCciPeriod = self.Param("CciPeriod", 20).SetDisplay("Cci Period", "Cci Period", "Strategy")
        self._pAtrMultiplier = self.Param("AtrMultiplier", 2.0).SetDisplay("Atr Multiplier", "Atr Multiplier", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 24).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalHistoryFile = self.Param("SignalHistoryFile", None).SetDisplay("Signal History File", "Signal History File", "Strategy")
        self._pSignalMaxAge = self.Param("SignalMaxAge", TimeSpan.FromDays(1)).SetDisplay("Signal Max Age", "Signal Max Age", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def CciPeriod(self):
        return int(self._pCciPeriod.Value)

    @CciPeriod.setter
    def CciPeriod(self, value):
        self._pCciPeriod.Value = value

    @property
    def AtrMultiplier(self):
        return float(self._pAtrMultiplier.Value)

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._pAtrMultiplier.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SignalHistoryFile(self):
        return self._pSignalHistoryFile.Value

    @SignalHistoryFile.setter
    def SignalHistoryFile(self, value):
        self._pSignalHistoryFile.Value = value

    @property
    def SignalMaxAge(self):
        return self._pSignalMaxAge.Value

    @SignalMaxAge.setter
    def SignalMaxAge(self, value):
        self._pSignalMaxAge.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._observations = []
        self._observation_index = -1
        self._previous_price = self._previous_pcr = self._previous_cci = None
        self._latest_atr = self._fill_price = self._distance = 0.0

    def OnReseted(self):
        super(cci_put_call_ratio_divergence_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(cci_put_call_ratio_divergence_strategy, self).OnStarted2(time)
        self._reset_state()
        self._load_observations()
        self._cci = CommodityChannelIndex()
        self._cci.Length = self.CciPeriod
        self._atr = AverageTrueRange()
        self._atr.Length = 14
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._cci)
            self._plot(self.CreateChartArea(), self._atr)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _record_pending(self, order):
        self._pending_order = order

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _apply_target(self, target):
        if not isinstance(target, Decimal):
            target = Decimal(target)
        delta = Decimal.Subtract(target, self.Position)
        if delta > 0:
            self._pending_order = self.BuyMarket(delta)
        elif delta < 0:
            self._pending_order = self.SellMarket(Decimal.Negate(delta))

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        cci = self._candle_value(self._cci,candle)
        self._latest_atr = self._candle_value(self._atr,candle)
        row = self._read_observation(candle.OpenTime)
        if row is None:
            self._previous_price = self._previous_pcr = self._previous_cci = None
            self._trade_signals(False,False,True,True)
            return
        prior_price,prior_pcr,prior_cci = self._previous_price,self._previous_pcr,self._previous_cci
        price = float(candle.ClosePrice)
        if self._cci.IsFormed:
            self._previous_price,self._previous_pcr,self._previous_cci = price,row[0],cci
        if not self._atr.IsFormed or prior_price is None or prior_pcr is None or prior_cci is None:
            return
        long_risk = self.Position > 0 and self._distance > 0 and price <= self._fill_price-self._distance
        short_risk = self.Position < 0 and self._distance > 0 and price >= self._fill_price+self._distance
        self._trade_signals(price < prior_price and row[0] > prior_pcr and prior_cci >= -100 and cci < -100,
            price > prior_price and row[0] < prior_pcr and prior_cci <= 100 and cci > 100,cci >= 20 or long_risk,cci <= -20 or short_risk)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if not cooling and side != 0 and (position > 0)-(position < 0) != side:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
        elif not cooling and side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def _load_observations(self):
        if not self.SignalHistoryFile or not File.Exists(self.SignalHistoryFile) or self.SignalMaxAge <= TimeSpan.Zero:
            raise InvalidOperationException("SignalHistoryFile and a positive SignalMaxAge are required.")
        lines = list(File.ReadAllLines(self.SignalHistoryFile))
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,PutCallRatio":
            raise InvalidOperationException("SignalHistoryFile has an invalid header or contains no observations.")
        keys = set()
        for line in lines[1:]:
            cells = [cell.strip() for cell in line.split(",")]
            if len(cells) != 3:
                raise InvalidOperationException("SignalHistoryFile contains an invalid row.")
            try:
                published = DateTime.ParseExact(cells[0],"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)
                values = [float(Decimal.Parse(cell,NumberStyles.Float,CultureInfo.InvariantCulture)) for cell in cells[2:]]
            except:
                raise InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or numeric factor.")
            key = (published.Ticks,cells[1].upper())
            if published.Kind != DateTimeKind.Utc or not cells[1] or key in keys:
                raise InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or duplicate observation.")
            keys.add(key)
            if values[0] < 0:
                raise InvalidOperationException("SignalHistoryFile contains an out-of-range factor.")
            if cells[1].upper() == self.Security.Id.upper():
                self._observations.append((published,values))
        self._observations.sort(key=lambda row:row[0].Ticks)

    def _read_observation(self,time):
        while self._observation_index+1 < len(self._observations) and self._observations[self._observation_index+1][0] <= time:
            self._observation_index += 1
        if self._observation_index < 0:
            return None
        row = self._observations[self._observation_index]
        return row[1] if time-row[0] <= self.SignalMaxAge else None

    def _record_fill(self,subscription,trade):
        if self.Position != 0:
            self._fill_price = float(trade.Trade.TradePrice)
            self._distance = self._latest_atr*self.AtrMultiplier

    def CreateClone(self):
        return cci_put_call_ratio_divergence_strategy()
