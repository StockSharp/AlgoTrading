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
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Sides, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class three_red_green_volatility_strategy(Strategy):
    def __init__(self):
        super(three_red_green_volatility_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pMaxTradeDuration = self.Param("MaxTradeDuration", 20).SetDisplay("Max Trade Duration", "Max Trade Duration", "Strategy")
        self._pAtrPeriod = self.Param("AtrPeriod", 14).SetDisplay("Atr Period", "Atr Period", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 12).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pIsGreenExitEnabled = self.Param("IsGreenExitEnabled", True).SetDisplay("Is Green Exit Enabled", "Is Green Exit Enabled", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def MaxTradeDuration(self):
        return int(self._pMaxTradeDuration.Value)

    @MaxTradeDuration.setter
    def MaxTradeDuration(self, value):
        self._pMaxTradeDuration.Value = value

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
    def IsGreenExitEnabled(self):
        return self._pIsGreenExitEnabled.Value

    @IsGreenExitEnabled.setter
    def IsGreenExitEnabled(self, value):
        self._pIsGreenExitEnabled.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._bar_index = -1
        self._entry_index = -1
        self._peak = 0.0
        self._red = 0
        self._green = 0

    def OnReseted(self):
        super(three_red_green_volatility_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(three_red_green_volatility_strategy, self).OnStarted2(time)
        self._reset_state()
        if self.AtrPeriod < 0 or self.MaxTradeDuration < 1:
            raise InvalidOperationException("The ATR period cannot be negative and the holding period must be positive.")
        self._atr = AverageTrueRange()
        self._atr.Length = max(1, self.AtrPeriod)
        self._atr_average = SimpleMovingAverage()
        self._atr_average.Length = 30
        if self.CooldownBars < 0:
            raise InvalidOperationException("The cooldown cannot be negative.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)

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
        self._bar_index += 1
        self._red = self._red + 1 if candle.ClosePrice < candle.OpenPrice else 0
        self._green = self._green + 1 if candle.ClosePrice > candle.OpenPrice else 0
        atr = self._candle_value(self._atr, candle)
        average = self._number_value(self._atr_average, atr, candle.OpenTime) if self._atr.IsFormed else 0.0
        if self.AtrPeriod > 0 and not self._atr_average.IsFormed:
            return
        is_buy = self._red >= 3 and (self.AtrPeriod == 0 or atr > average)
        is_sell = False
        if self._cooldown > 0:
            self._cooldown -= 1
        can_enter = self._cooldown == 0
        if not self._can_trade:
            return
        price = float(candle.ClosePrice)
        if self.Position > 0:
            self._peak = max(self._peak, price)
        expired = self._entry_index >= 0 and self._bar_index - self._entry_index >= self.MaxTradeDuration
        target = None
        if self.Position > 0 and (self.IsGreenExitEnabled and self._green >= 3 or expired or is_sell):
            target = Decimal.Zero
        if self.Position < 0 and (False or expired or is_buy):
            target = Decimal.Zero
        if can_enter:
            if is_buy and self.Position <= 0:
                target = self.Volume
            elif is_sell and self.Position >= 0:
                target = Decimal.Negate(self.Volume)
        if target is not None and target != self.Position:
            self._apply_target(target)
            if target != 0:
                self._entry_index = self._bar_index
                self._peak = price

            self._cooldown = self.CooldownBars

    def CreateClone(self):
        return three_red_green_volatility_strategy()
