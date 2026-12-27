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


class ao_ac_trading_zones_strategy(Strategy):
    def __init__(self):
        super(ao_ac_trading_zones_strategy, self).__init__()
        self._pEmaLength = self.Param("EmaLength", 50).SetDisplay("Ema Length", "Ema Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 350).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pTeethLength = self.Param("TeethLength", 8).SetDisplay("Teeth Length", "Teeth Length", "Strategy")
        self._pTeethShift = self.Param("TeethShift", 5).SetDisplay("Teeth Shift", "Teeth Shift", "Strategy")
        self._pAoFastLength = self.Param("AoFastLength", 5).SetDisplay("Ao Fast Length", "Ao Fast Length", "Strategy")
        self._pAoSlowLength = self.Param("AoSlowLength", 34).SetDisplay("Ao Slow Length", "Ao Slow Length", "Strategy")
        self._pAcLength = self.Param("AcLength", 5).SetDisplay("Ac Length", "Ac Length", "Strategy")
        self._pFractalLength = self.Param("FractalLength", 2).SetDisplay("Fractal Length", "Fractal Length", "Strategy")
        self._pMaxPyramids = self.Param("MaxPyramids", 5).SetDisplay("Max Pyramids", "Max Pyramids", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def EmaLength(self):
        return int(self._pEmaLength.Value)

    @EmaLength.setter
    def EmaLength(self, value):
        self._pEmaLength.Value = value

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
    def TeethLength(self):
        return int(self._pTeethLength.Value)

    @TeethLength.setter
    def TeethLength(self, value):
        self._pTeethLength.Value = value

    @property
    def TeethShift(self):
        return int(self._pTeethShift.Value)

    @TeethShift.setter
    def TeethShift(self, value):
        self._pTeethShift.Value = value

    @property
    def AoFastLength(self):
        return int(self._pAoFastLength.Value)

    @AoFastLength.setter
    def AoFastLength(self, value):
        self._pAoFastLength.Value = value

    @property
    def AoSlowLength(self):
        return int(self._pAoSlowLength.Value)

    @AoSlowLength.setter
    def AoSlowLength(self, value):
        self._pAoSlowLength.Value = value

    @property
    def AcLength(self):
        return int(self._pAcLength.Value)

    @AcLength.setter
    def AcLength(self, value):
        self._pAcLength.Value = value

    @property
    def FractalLength(self):
        return int(self._pFractalLength.Value)

    @FractalLength.setter
    def FractalLength(self, value):
        self._pFractalLength.Value = value

    @property
    def MaxPyramids(self):
        return int(self._pMaxPyramids.Value)

    @MaxPyramids.setter
    def MaxPyramids(self, value):
        self._pMaxPyramids.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._teeth_values = []
        self._fractals = []
        self._previous_ao = self._previous_ac = None
        self._last_high = self._previous_high = self._last_low = self._previous_low = self._stop = None
        self._green = self._layers = self._cooldown = 0

    def OnReseted(self):
        super(ao_ac_trading_zones_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(ao_ac_trading_zones_strategy, self).OnStarted2(time)
        self._reset_state()
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._teeth = SmoothedMovingAverage()
        self._teeth.Length = self.TeethLength
        self._aoFast = SimpleMovingAverage()
        self._aoFast.Length = self.AoFastLength
        self._aoSlow = SimpleMovingAverage()
        self._aoSlow.Length = self.AoSlowLength
        self._ac = SimpleMovingAverage()
        self._ac.Length = self.AcLength
        if self.TeethShift < 0 or self.FractalLength < 1 or not 1 <= self.MaxPyramids <= 5 or self.CooldownBars < 0:
            raise InvalidOperationException("Invalid teeth shift, fractal radius, pyramid count or cooldown.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(area, self._teeth)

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
        ema = self._candle_value(self._ema, candle)
        teeth = self._number_value(self._teeth, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        aoFast = self._number_value(self._aoFast, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        aoSlow = self._number_value(self._aoSlow, float(candle.HighPrice + candle.LowPrice) / 2.0, candle.OpenTime)
        if self._teeth.IsFormed:
            self._teeth_values.append(teeth)
            if len(self._teeth_values) > self.TeethShift + 1:
                self._teeth_values.pop(0)
        self._fractals.append((float(candle.HighPrice), float(candle.LowPrice)))
        if len(self._fractals) > self.FractalLength * 2 + 1:
            self._fractals.pop(0)
        if len(self._fractals) == self.FractalLength * 2 + 1:
            pivot = self._fractals[self.FractalLength]
            around = [bar for index, bar in enumerate(self._fractals) if index != self.FractalLength]
            if all(pivot[0] > bar[0] for bar in around):
                self._previous_high, self._last_high = self._last_high, pivot[0]
            if all(pivot[1] < bar[1] for bar in around):
                self._previous_low, self._last_low = self._last_low, pivot[1]
        ao = aoFast - aoSlow
        ac = ao - self._number_value(self._ac, ao, candle.OpenTime) if self._aoFast.IsFormed and self._aoSlow.IsFormed else 0.0
        previous_ao, previous_ac = self._previous_ao, self._previous_ac
        if self._aoFast.IsFormed and self._aoSlow.IsFormed:
            self._previous_ao = ao
        if self._ac.IsFormed:
            self._previous_ac = ac
        if not self._ema.IsFormed or not self._teeth.IsFormed or not self._aoFast.IsFormed or not self._aoSlow.IsFormed:
            return
        if len(self._teeth_values) <= self.TeethShift or previous_ao is None or previous_ac is None:
            return
        is_green = float(candle.ClosePrice) > self._teeth_values[0] and float(candle.ClosePrice) > ema and ao > previous_ao and ac > previous_ac
        self._green = self._green + 1 if is_green else 0
        if self._cooldown > 0:
            self._cooldown -= 1
        if not self._can_trade:
            return
        bearish = self._previous_high is not None and self._previous_low is not None and self._last_high < self._previous_high and self._last_low < self._previous_low
        if self.Position > 0 and (bearish or self._stop is not None and float(candle.ClosePrice) < self._stop):
            self._apply_target(Decimal.Zero)
            self._cooldown = self.CooldownBars
            self._layers = 0
            self._stop = None
            return
        if self.Position > 0 and self._green == 5:
            self._stop = float(candle.LowPrice) if self._stop is None else max(self._stop, float(candle.LowPrice))
        if self._green < 2 or self._layers >= self.MaxPyramids or self.Position == 0 and self._cooldown > 0:
            return
        if self.Position == 0:
            self._layers = 0
        self._apply_target(Decimal.Add(self.Position, self.Volume))
        self._layers += 1

    def CreateClone(self):
        return ao_ac_trading_zones_strategy()
