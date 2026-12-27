import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import Array, String, Int32, DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class arpit_bollinger_band_strategy(Strategy):
    def __init__(self):
        super(arpit_bollinger_band_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pBollingerLength = self.Param("BollingerLength", 20).SetDisplay("Bollinger Length", "Bollinger Length", "Strategy")
        self._pBollingerMultiplier = self.Param("BollingerMultiplier", 1.5).SetDisplay("Bollinger Multiplier", "Bollinger Multiplier", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 350).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pStopBufferPercent = self.Param("StopBufferPercent", 5.0).SetDisplay("Stop Buffer Percent", "Stop Buffer Percent", "Strategy")
        self._pRewardRatio = self.Param("RewardRatio", 2.0).SetDisplay("Reward Ratio", "Reward Ratio", "Strategy")
        self.OrderRegistering += self._record_pending
        self.OwnTradeReceived += self._record_fill
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def BollingerLength(self):
        return int(self._pBollingerLength.Value)

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._pBollingerLength.Value = value

    @property
    def BollingerMultiplier(self):
        return float(self._pBollingerMultiplier.Value)

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._pBollingerMultiplier.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def StopBufferPercent(self):
        return float(self._pStopBufferPercent.Value)

    @StopBufferPercent.setter
    def StopBufferPercent(self, value):
        self._pStopBufferPercent.Value = value

    @property
    def RewardRatio(self):
        return float(self._pRewardRatio.Value)

    @RewardRatio.setter
    def RewardRatio(self, value):
        self._pRewardRatio.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._fill_position = Decimal.Zero
        self._entry_price = 0.0
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._bar_index = -1
        self._entry_index = -1
        self._peak = 0.0
        self._bars = []
        self._entry_stop = 0.0

    def OnReseted(self):
        super(arpit_bollinger_band_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(arpit_bollinger_band_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = ExponentialMovingAverage()
        self._mean.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength

        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _record_fill(self, subscription, fill):
        change = fill.Trade.TradeVolume if fill.Order.Side == Sides.Buy else Decimal.Negate(fill.Trade.TradeVolume)
        before = float(self._fill_position)
        signed = float(change)
        if before == 0 or before * signed > 0:
            self._entry_price = (self._entry_price * abs(before) + float(fill.Trade.TradePrice) * abs(signed)) / (abs(before) + abs(signed))
        elif abs(signed) > abs(before):
            self._entry_price = float(fill.Trade.TradePrice)
        self._fill_position = Decimal.Add(self._fill_position, change)
        if self._fill_position == 0:
            self._entry_price = 0.0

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

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._bar_index += 1
        mean = self._candle_value(self._mean, candle)
        deviation = self._candle_value(self._deviation, candle)

        if not self._mean.IsFormed or not self._deviation.IsFormed:
            return
        width = deviation * self.BollingerMultiplier
        previous = self._bars[0] if len(self._bars) >= 2 else None
        self._bars.append((float(candle.HighPrice), float(candle.LowPrice), float(candle.ClosePrice), mean - width, mean + width))
        if len(self._bars) > 2:
            self._bars.pop(0)
        if previous is None:
            return
        is_buy = previous[2] < previous[3] and float(candle.HighPrice) > previous[0]
        is_sell = previous[2] > previous[4] and float(candle.LowPrice) < previous[1]
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        elif self.Position < 0:
            self._peak = min(self._peak, price)
        expired = False
        target = None
        if self.Position > 0 and (price <= self._entry_stop or price >= self._entry_price + abs(self._entry_price - self._entry_stop) * self.RewardRatio or expired):
            target = Decimal.Zero
        if self.Position < 0 and (price >= self._entry_stop or price <= self._entry_price - abs(self._entry_price - self._entry_stop) * self.RewardRatio or expired):
            target = Decimal.Zero
        if can_enter and self.Position == 0:
            if is_buy and self.Position <= 0:
                target = self.Volume
            elif is_sell and self.Position >= 0:
                target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._entry_index = self._bar_index
                self._peak = price
                buffer = float(candle.HighPrice - candle.LowPrice) * self.StopBufferPercent / 100.0
                self._entry_stop = float(candle.LowPrice) - buffer if target > 0 else float(candle.HighPrice) + buffer
            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return arpit_bollinger_band_strategy()
