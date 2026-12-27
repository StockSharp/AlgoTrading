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


class tendency_ema_rsi_strategy(Strategy):
    def __init__(self):
        super(tendency_ema_rsi_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pRsiLength = self.Param("RsiLength", 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy")
        self._pEmaALength = self.Param("EmaALength", 10).SetDisplay("Ema ALength", "Ema ALength", "Strategy")
        self._pEmaBLength = self.Param("EmaBLength", 20).SetDisplay("Ema BLength", "Ema BLength", "Strategy")
        self._pEmaCLength = self.Param("EmaCLength", 100).SetDisplay("Ema CLength", "Ema CLength", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pIsLongEnabled = self.Param("IsLongEnabled", True).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy")
        self._pIsShortEnabled = self.Param("IsShortEnabled", False).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy")
        self._pProfitBars = self.Param("ProfitBars", 0).SetDisplay("Profit Bars", "Profit Bars", "Strategy")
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
    def RsiLength(self):
        return int(self._pRsiLength.Value)

    @RsiLength.setter
    def RsiLength(self, value):
        self._pRsiLength.Value = value

    @property
    def EmaALength(self):
        return int(self._pEmaALength.Value)

    @EmaALength.setter
    def EmaALength(self, value):
        self._pEmaALength.Value = value

    @property
    def EmaBLength(self):
        return int(self._pEmaBLength.Value)

    @EmaBLength.setter
    def EmaBLength(self, value):
        self._pEmaBLength.Value = value

    @property
    def EmaCLength(self):
        return int(self._pEmaCLength.Value)

    @EmaCLength.setter
    def EmaCLength(self, value):
        self._pEmaCLength.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def IsLongEnabled(self):
        return self._pIsLongEnabled.Value

    @IsLongEnabled.setter
    def IsLongEnabled(self, value):
        self._pIsLongEnabled.Value = value

    @property
    def IsShortEnabled(self):
        return self._pIsShortEnabled.Value

    @IsShortEnabled.setter
    def IsShortEnabled(self, value):
        self._pIsShortEnabled.Value = value

    @property
    def ProfitBars(self):
        return int(self._pProfitBars.Value)

    @ProfitBars.setter
    def ProfitBars(self, value):
        self._pProfitBars.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._a = None
        self._b = None
        self._c = None
        self._rsi = None
        self._cooldown = 0
        self._entry_price,self._filled_position = 0.0,0.0
        self._previous_a,self._previous_b = None,None
        self._holding_bars,self._position_sign = 0,0

    def OnReseted(self):
        super(tendency_ema_rsi_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(tendency_ema_rsi_strategy, self).OnStarted2(time)
        self._reset_state()
        self._a = ExponentialMovingAverage()
        self._a.Length = self.EmaALength
        self._b = ExponentialMovingAverage()
        self._b.Length = self.EmaBLength
        self._c = ExponentialMovingAverage()
        self._c.Length = self.EmaCLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._a)
            self._plot(area, self._b)
            self._plot(area, self._c)
            self._plot(self.CreateChartArea(), self._rsi)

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

        a,b,c,rsi = self._candle_value(self._a,candle),self._candle_value(self._b,candle),self._candle_value(self._c,candle),self._candle_value(self._rsi,candle)
        pa,pb = self._previous_a,self._previous_b
        if self._a.IsFormed:
            self._previous_a = a
        if self._b.IsFormed:
            self._previous_b = b
        if not self._a.IsFormed or not self._b.IsFormed or not self._c.IsFormed or not self._rsi.IsFormed or pa is None or pb is None:
            return
        position = float(self.Position)
        side = (position > 0)-(position < 0)
        if side != self._position_sign:
            self._holding_bars = 0
        self._position_sign = side
        if side != 0:
            self._holding_bars += 1
        close,opn = float(candle.ClosePrice),float(candle.OpenPrice)
        profitable = self.ProfitBars > 0 and self._holding_bars >= self.ProfitBars and self._entry_price > 0 and (close-self._entry_price)*side > 0
        self._trade_signals(self.IsLongEnabled and a > b and pa <= pb and a > c and b > c and close > opn,
            self.IsShortEnabled and a < b and pa >= pb and a < c and b < c and close < opn,rsi > 70 or profitable,rsi < 30 or profitable)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        position = float(self.Position)
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            self._cooldown = self.CooldownBars
            return
        direction = 1 if buy else -1 if sell else 0
        if not cooling and direction != 0 and position == 0:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return


    def _record_fill(self,subscription,trade):
        price,quantity = float(trade.Trade.TradePrice),float(trade.Trade.TradeVolume)
        signed = quantity if trade.Order.Side == Sides.Buy else -quantity
        old = self._filled_position
        if old == 0 or (old+signed > 0)-(old+signed < 0) != (old > 0)-(old < 0):
            self._entry_price = price
        elif (signed > 0) == (old > 0):
            self._entry_price = (self._entry_price*abs(old)+price*quantity)/(abs(old)+quantity)
        self._filled_position += signed
        if self._filled_position == 0:
            self._entry_price = 0.0

    def CreateClone(self):
        return tendency_ema_rsi_strategy()
