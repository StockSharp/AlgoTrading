import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Math, Convert, InvalidOperationException
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_bands_mean_reversion_strategy(Strategy):
    """Long-only mean reversion between current-inclusive population Bollinger bands."""

    def __init__(self):
        super(bollinger_bands_mean_reversion_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Number of finished closes in the population band window.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Positive population standard-deviation multiplier.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = None

    @property
    def BollingerLength(self):
        return self._settings["BollingerLength"].Value

    @BollingerLength.setter
    def BollingerLength(self, value):
        self._settings["BollingerLength"].Value = value

    @property
    def BollingerMultiplier(self):
        return self._settings["BollingerMultiplier"].Value

    @BollingerMultiplier.setter
    def BollingerMultiplier(self, value):
        self._settings["BollingerMultiplier"].Value = value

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
        super(bollinger_bands_mean_reversion_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        super(bollinger_bands_mean_reversion_strategy, self).OnStarted2(time)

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
        center = self._read(self._average, candle.ClosePrice, candle.OpenTime)
        spread = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        if center is None or spread is None or not self._can_trade():
            return
        if self.Position > 0 and candle.ClosePrice > center + self.BollingerMultiplier * spread:
            self._move_to(Decimal.Zero)
        elif self.Position == 0 and candle.ClosePrice < center - self.BollingerMultiplier * spread:
            self._move_to(self.Volume)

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
        return bollinger_bands_mean_reversion_strategy()
