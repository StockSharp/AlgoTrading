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


class squeeze_pro_overlays_strategy(Strategy):
    def __init__(self):
        super(squeeze_pro_overlays_strategy, self).__init__()
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(30))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSqueezeLength = self.Param("SqueezeLength", 20).SetDisplay("Squeeze Length", "Squeeze Length", "Strategy")
        self._pCooldownBars = self.Param("CooldownBars", 10).SetDisplay("Cooldown Bars", "Cooldown Bars", "Strategy")
        self._pBbMultiplier = self.Param("BbMultiplier", 2.0).SetDisplay("Bb Multiplier", "Bb Multiplier", "Strategy")
        self._pKeltnerNarrow = self.Param("KeltnerNarrow", 1.0).SetDisplay("Keltner Narrow", "Keltner Narrow", "Strategy")
        self._pKeltnerMedium = self.Param("KeltnerMedium", 1.5).SetDisplay("Keltner Medium", "Keltner Medium", "Strategy")
        self._pKeltnerWide = self.Param("KeltnerWide", 2.0).SetDisplay("Keltner Wide", "Keltner Wide", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SqueezeLength(self):
        return int(self._pSqueezeLength.Value)

    @SqueezeLength.setter
    def SqueezeLength(self, value):
        self._pSqueezeLength.Value = value

    @property
    def CooldownBars(self):
        return int(self._pCooldownBars.Value)

    @CooldownBars.setter
    def CooldownBars(self, value):
        self._pCooldownBars.Value = value

    @property
    def BbMultiplier(self):
        return float(self._pBbMultiplier.Value)

    @BbMultiplier.setter
    def BbMultiplier(self, value):
        self._pBbMultiplier.Value = value

    @property
    def KeltnerNarrow(self):
        return float(self._pKeltnerNarrow.Value)

    @KeltnerNarrow.setter
    def KeltnerNarrow(self, value):
        self._pKeltnerNarrow.Value = value

    @property
    def KeltnerMedium(self):
        return float(self._pKeltnerMedium.Value)

    @KeltnerMedium.setter
    def KeltnerMedium(self, value):
        self._pKeltnerMedium.Value = value

    @property
    def KeltnerWide(self):
        return float(self._pKeltnerWide.Value)

    @KeltnerWide.setter
    def KeltnerWide(self, value):
        self._pKeltnerWide.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._mean = None
        self._deviation = None
        self._ema = None
        self._atr = None
        self._slope = None
        self._cooldown = 0
        self._squeeze = "None"

    def OnReseted(self):
        super(squeeze_pro_overlays_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(squeeze_pro_overlays_strategy, self).OnStarted2(time)
        self._reset_state()
        self._mean = SimpleMovingAverage()
        self._mean.Length = self.SqueezeLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.SqueezeLength
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.SqueezeLength
        self._atr = AverageTrueRange()
        self._atr.Length = self.SqueezeLength
        self._slope = LinearRegSlope()
        self._slope.Length = self.SqueezeLength
        if self.BbMultiplier <= 0 or self.KeltnerNarrow <= 0 or self.KeltnerMedium <= self.KeltnerNarrow or self.KeltnerWide <= self.KeltnerMedium:
            raise InvalidOperationException("Keltner widths must be positive and strictly increasing.")
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._mean)
            self._plot(area, self._ema)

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

        mean,deviation = self._candle_value(self._mean,candle),self._candle_value(self._deviation,candle)
        ema,atr,slope = self._candle_value(self._ema,candle),self._candle_value(self._atr,candle),self._candle_value(self._slope,candle)
        if not all(indicator.IsFormed for indicator in (self._mean,self._deviation,self._ema,self._atr,self._slope)):
            return
        def inside(width):
            return mean+self.BbMultiplier*deviation < ema+width*atr and mean-self.BbMultiplier*deviation > ema-width*atr
        previous = self._squeeze
        self._squeeze = "Narrow" if inside(self.KeltnerNarrow) else "Medium" if inside(self.KeltnerMedium) else "Wide" if inside(self.KeltnerWide) else "None"
        released = previous != "None" and self._squeeze == "None"
        self._trade_signals(released and slope > 0,released and slope < 0,released and slope < 0,released and slope > 0)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        position = float(self.Position)
        direction = 1 if buy else -1 if sell else 0
        if not cooling and direction != 0 and (position > 0)-(position < 0) != direction:
            self._apply_target(self.Volume if direction > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.CooldownBars
            return
        if position > 0 and close_long or position < 0 and close_short:
            self._apply_target(0)
            self._cooldown = self.CooldownBars


    @property
    def LastSqueezeLevel(self):
        return self._squeeze

    def CreateClone(self):
        return squeeze_pro_overlays_strategy()
