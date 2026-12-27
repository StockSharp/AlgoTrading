import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class adaptive_bollinger_breakout_strategy(Strategy):
    def __init__(self):
        super(adaptive_bollinger_breakout_strategy, self).__init__()
        self._pMinBollingerPeriod = self.Param("MinBollingerPeriod", 10).SetDisplay("Min Bollinger Period", "Min Bollinger Period", "Strategy")
        self._pMaxBollingerPeriod = self.Param("MaxBollingerPeriod", 30).SetDisplay("Max Bollinger Period", "Max Bollinger Period", "Strategy")
        self._pMinBollingerDeviation = self.Param("MinBollingerDeviation", 1.5).SetDisplay("Min Bollinger Deviation", "Min Bollinger Deviation", "Strategy")
        self._pMaxBollingerDeviation = self.Param("MaxBollingerDeviation", 2.5).SetDisplay("Max Bollinger Deviation", "Max Bollinger Deviation", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 6).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def MinBollingerPeriod(self):
        return int(self._pMinBollingerPeriod.Value)

    @MinBollingerPeriod.setter
    def MinBollingerPeriod(self, value):
        self._pMinBollingerPeriod.Value = value

    @property
    def MaxBollingerPeriod(self):
        return int(self._pMaxBollingerPeriod.Value)

    @MaxBollingerPeriod.setter
    def MaxBollingerPeriod(self, value):
        self._pMaxBollingerPeriod.Value = value

    @property
    def MinBollingerDeviation(self):
        return float(self._pMinBollingerDeviation.Value)

    @MinBollingerDeviation.setter
    def MinBollingerDeviation(self, value):
        self._pMinBollingerDeviation.Value = value

    @property
    def MaxBollingerDeviation(self):
        return float(self._pMaxBollingerDeviation.Value)

    @MaxBollingerDeviation.setter
    def MaxBollingerDeviation(self, value):
        self._pMaxBollingerDeviation.Value = value

    @property
    def AtrPeriod(self):
        return int(self._pAtrPeriod.Value)

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._pAtrPeriod.Value = value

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

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._atr_total = 0.0
        self._atr_count = 0

    def OnReseted(self):
        super(adaptive_bollinger_breakout_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(adaptive_bollinger_breakout_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.MinBollingerPeriod > self.MaxBollingerPeriod or self.MinBollingerDeviation > self.MaxBollingerDeviation:
            raise InvalidOperationException("Adaptive band minima must not exceed their maxima.")
        self._fast = BollingerBands()
        self._fast.Length = self.MinBollingerPeriod
        self._fast.Width = Decimal(self.MaxBollingerDeviation)
        self._slow = BollingerBands()
        self._slow.Length = self.MaxBollingerPeriod
        self._slow.Width = Decimal(self.MinBollingerDeviation)
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(1.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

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
        fast = process_candle(self._fast,candle)
        slow = process_candle(self._slow,candle)
        atr = self._candle_value(self._atr,candle)
        if self._atr.IsFormed:
            self._atr_total += atr
            self._atr_count += 1
        if not self._atr.IsFormed or not self._fast.IsFormed or not self._slow.IsFormed:
            return
        bands = fast if atr >= self._atr_total/self._atr_count else slow
        if bands.MovingAverage is None or bands.UpBand is None or bands.LowBand is None:
            return
        price,mean = float(candle.ClosePrice),float(bands.MovingAverage)
        self._trade_signals(price > float(bands.UpBand),price < float(bands.LowBand),price <= mean,price >= mean)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.CooldownBars
        elif not cooling and side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return adaptive_bollinger_breakout_strategy()
