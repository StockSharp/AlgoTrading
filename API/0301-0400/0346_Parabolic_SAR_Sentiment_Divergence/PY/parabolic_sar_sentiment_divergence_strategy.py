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


class parabolic_sar_sentiment_divergence_strategy(Strategy):
    def __init__(self):
        super(parabolic_sar_sentiment_divergence_strategy, self).__init__()
        self._pStartAf = self.Param("StartAf", 0.02).SetDisplay("Start Af", "Start Af", "Strategy")
        self._pMaxAf = self.Param("MaxAf", 0.2).SetDisplay("Max Af", "Max Af", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 24).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSignalHistoryFile = self.Param("SignalHistoryFile", None).SetDisplay("Signal History File", "Signal History File", "Strategy")
        self._pSignalMaxAge = self.Param("SignalMaxAge", TimeSpan.FromDays(1)).SetDisplay("Signal Max Age", "Signal Max Age", "Strategy")
        self._pDivergenceLookback = self.Param("DivergenceLookback", 5).SetDisplay("Divergence Lookback", "Divergence Lookback", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def StartAf(self):
        return float(self._pStartAf.Value)

    @StartAf.setter
    def StartAf(self, value):
        self._pStartAf.Value = value

    @property
    def MaxAf(self):
        return float(self._pMaxAf.Value)

    @MaxAf.setter
    def MaxAf(self, value):
        self._pMaxAf.Value = value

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

    @property
    def DivergenceLookback(self):
        return int(self._pDivergenceLookback.Value)

    @DivergenceLookback.setter
    def DivergenceLookback(self, value):
        self._pDivergenceLookback.Value = value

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
        self._pivots = []
        self._fill_price = self._best = 0.0

    def OnReseted(self):
        super(parabolic_sar_sentiment_divergence_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(parabolic_sar_sentiment_divergence_strategy, self).OnStarted2(time)
        self._reset_state()
        self._load_observations()
        self._sar = ParabolicSar()
        self._sar.Acceleration = Decimal(self.StartAf)
        self._sar.AccelerationStep = Decimal(self.StartAf)
        self._sar.AccelerationMax = Decimal(self.MaxAf)
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._sar)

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
        line = self._candle_value(self._sar,candle)
        row = self._read_observation(candle.OpenTime)
        if row is None:
            self._trade_signals(False,False,True,True)
            return
        divergence = self._divergence()
        ready = len(self._pivots) >= self.DivergenceLookback*2
        price = float(candle.ClosePrice)
        self._pivots.append((float(candle.HighPrice),float(candle.LowPrice),row[0]))
        self._pivots = self._pivots[-self.DivergenceLookback*2:]
        if not ready or not self._sar.IsFormed:
            return
        if self.Position != 0:
            self._best = max(self._best,price) if self.Position > 0 else min(self._best,price)
        long_risk = self.Position > 0 and (price <= self._best*0.98 or price >= self._fill_price*1.02)
        short_risk = self.Position < 0 and (price >= self._best*1.02 or price <= self._fill_price*0.98)
        self._trade_signals(divergence > 0 and price > line,divergence < 0 and price < line,price < line or long_risk,price > line or short_risk)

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
        if len(lines) < 2 or lines[0].strip() != "PublishedAt,SecurityId,Sentiment":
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
            if values[0] < -1 or values[0] > 1:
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

    def _divergence(self):
        n = self.DivergenceLookback
        if len(self._pivots) < n*2:
            return 0
        older,recent = self._pivots[:n],self._pivots[n:]
        old_low,new_low = min(older,key=lambda x:x[1]),min(recent,key=lambda x:x[1])
        old_high,new_high = max(older,key=lambda x:x[0]),max(recent,key=lambda x:x[0])
        if new_low[1] < old_low[1] and new_low[2] > old_low[2]:
            return 1
        return -1 if new_high[0] > old_high[0] and new_high[2] < old_high[2] else 0

    def _record_fill(self,subscription,trade):
        if self.Position != 0:
            self._fill_price = self._best = float(trade.Trade.TradePrice)

    def CreateClone(self):
        return parabolic_sar_sentiment_divergence_strategy()
