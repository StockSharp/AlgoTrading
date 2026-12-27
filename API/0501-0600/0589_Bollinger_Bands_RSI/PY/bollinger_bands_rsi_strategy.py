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
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_bands_rsi_strategy(Strategy):
    """Long-only Bollinger mean reversion filtered by Wilder RSI with independent band and RSI-cross exits."""

    def __init__(self):
        super(bollinger_bands_rsi_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Population close band length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Positive population-deviation band multiplier.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI close period.", "Parameters")
        self._settings["Oversold"] = self.Param("Oversold", Decimal.Parse("30", CultureInfo.InvariantCulture)).SetDisplay("Oversold", "Exclusive RSI upper bound for a long entry.", "Parameters")
        self._settings["Overbought"] = self.Param("Overbought", Decimal.Parse("70", CultureInfo.InvariantCulture)).SetDisplay("Overbought", "Exclusive RSI lower bound for an upper-band exit.", "Parameters")
        self._settings["RsiExitLevel"] = self.Param("RsiExitLevel", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("RsiExitLevel", "Upward RSI crossing closes the entire long; 100 prevents this crossing.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._deviation = self._rsi = None
        self._previous_rsi = None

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
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def Oversold(self):
        return self._settings["Oversold"].Value

    @Oversold.setter
    def Oversold(self, value):
        self._settings["Oversold"].Value = value

    @property
    def Overbought(self):
        return self._settings["Overbought"].Value

    @Overbought.setter
    def Overbought(self, value):
        self._settings["Overbought"].Value = value

    @property
    def RsiExitLevel(self):
        return self._settings["RsiExitLevel"].Value

    @RsiExitLevel.setter
    def RsiExitLevel(self, value):
        self._settings["RsiExitLevel"].Value = value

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
        super(bollinger_bands_rsi_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._deviation = self._rsi = None
        self._previous_rsi = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0 or self.RsiLength < 1 or self.Oversold < 0 or self.Overbought > 100 or self.Oversold >= self.Overbought or not 0 <= self.RsiExitLevel <= 100:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        super(bollinger_bands_rsi_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)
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
        center = self._read(self._average, candle.ClosePrice, candle.OpenTime)
        spread = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        value = self._read(self._rsi, candle.ClosePrice, candle.OpenTime)
        previous = self._previous_rsi
        self._previous_rsi = value
        if center is None or spread is None or value is None or not self._can_trade():
            return
        if self.Position > 0:
            if previous is not None and previous <= self.RsiExitLevel and value > self.RsiExitLevel or candle.ClosePrice > center + self.BollingerMultiplier * spread and value > self.Overbought:
                self._move_to(Decimal.Zero)
        elif self.Position == 0 and candle.ClosePrice < center - self.BollingerMultiplier * spread and value < self.Oversold:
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
        return bollinger_bands_rsi_strategy()
