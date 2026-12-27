import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class color_gradient_framework_strategy(Strategy):
    """Color Gradient Framework Strategy"""

    def __init__(self):
        super(color_gradient_framework_strategy, self).__init__()
        self._settings = {}
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI length.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._rsi = None
        self._previous_rsi = None
        self._gradient_color = None

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(color_gradient_framework_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._rsi = None
        self._previous_rsi = None
        self._gradient_color = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.RsiLength < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        super(color_gradient_framework_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(self.CreateChartArea(), self._rsi)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        rsi = self._read(self._rsi, candle.ClosePrice, candle.OpenTime); prior = self._previous_rsi; self._previous_rsi = rsi
        if rsi is None: return
        self._gradient_color = self.CalculateGradient(rsi)
        if not self._can_trade() or prior is None: return
        if prior <= Decimal(50) and rsi > Decimal(50): self._move_to(self.Volume)
        elif prior >= Decimal(50) and rsi < Decimal(50): self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed else None

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    @property
    def GradientColor(self):
        return self._gradient_color

    def CalculateGradient(self, rsi):
        if rsi < 0 or rsi > 100: raise InvalidOperationException("RSI must be in [0,100].")
        green = int(Decimal(255) * rsi / Decimal(100))
        return UInt32(0xFF000000 | ((255 - green) << 16) | (green << 8))

    def CreateClone(self):
        return color_gradient_framework_strategy()
