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
from StockSharp.Algo.Indicators import SimpleMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class ce_xau_usdt_strategy(Strategy):
    """CE XAU/USDT Strategy"""

    def __init__(self):
        super(ce_xau_usdt_strategy, self).__init__()
        self._settings = {}
        self._settings["SmaPeriod"] = self.Param("SmaPeriod", 14).SetDisplay("SmaPeriod", "Close SMA length.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = None
        self._previous_close = self._previous_average = None

    @property
    def SmaPeriod(self):
        return self._settings["SmaPeriod"].Value

    @SmaPeriod.setter
    def SmaPeriod(self, value):
        self._settings["SmaPeriod"].Value = value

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
        super(ce_xau_usdt_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = None
        self._previous_close = self._previous_average = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.SmaPeriod < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage(); self._average.Length = self.SmaPeriod
        super(ce_xau_usdt_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)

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
        value = self._read(self._average, candle.ClosePrice, candle.OpenTime); close, prior = self._previous_close, self._previous_average
        self._previous_close, self._previous_average = candle.ClosePrice, value
        if not self._can_trade() or value is None or close is None or prior is None: return
        if close <= prior and candle.ClosePrice > value: self._move_to(self.Volume)
        elif close >= prior and candle.ClosePrice < value: self._move_to(-self.Volume)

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

    def CreateClone(self):
        return ce_xau_usdt_strategy()
