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
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_stochastic_trailing_stop_strategy(Strategy):
    """Bollinger and smoothed stochastic entries with actual-fill ATR trails checked before their next update."""

    def __init__(self):
        super(bollinger_stochastic_trailing_stop_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Population close band length.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Positive population-deviation band multiplier.", "Parameters")
        self._settings["StochasticLength"] = self.Param("StochasticLength", 14).SetDisplay("StochasticLength", "High-low window for raw stochastic K.", "Parameters")
        self._settings["StochasticSmoothing"] = self.Param("StochasticSmoothing", 3).SetDisplay("StochasticSmoothing", "Simple average period of stochastic K.", "Parameters")
        self._settings["Oversold"] = self.Param("Oversold", Decimal.Parse("20", CultureInfo.InvariantCulture)).SetDisplay("Oversold", "Exclusive stochastic upper bound for a long entry.", "Parameters")
        self._settings["Overbought"] = self.Param("Overbought", Decimal.Parse("80", CultureInfo.InvariantCulture)).SetDisplay("Overbought", "Exclusive stochastic lower bound for a short entry.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "Wilder ATR period.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("1.5", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "Positive ATR distance for the monotonic close-based trail.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = self._stochastic = self._deviation = self._atr = None
        self._prices = []
        self._entry_price = self._filled_position = self._planned_distance = self._extreme = self._stop_price = Decimal.Zero
        self.OwnTradeReceived += self._on_fill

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
    def StochasticLength(self):
        return self._settings["StochasticLength"].Value

    @StochasticLength.setter
    def StochasticLength(self, value):
        self._settings["StochasticLength"].Value = value

    @property
    def StochasticSmoothing(self):
        return self._settings["StochasticSmoothing"].Value

    @StochasticSmoothing.setter
    def StochasticSmoothing(self, value):
        self._settings["StochasticSmoothing"].Value = value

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
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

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
        super(bollinger_stochastic_trailing_stop_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = self._stochastic = self._deviation = self._atr = None
        self._prices = []
        self._entry_price = self._filled_position = self._planned_distance = self._extreme = self._stop_price = Decimal.Zero

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0 or self.StochasticLength < 1 or self.StochasticSmoothing < 1 or self.Oversold < 0 or self.Overbought > 100 or self.Oversold >= self.Overbought or self.AtrLength < 1 or self.AtrMultiplier <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage()
        self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.BollingerLength
        self._stochastic = SimpleMovingAverage()
        self._stochastic.Length = self.StochasticSmoothing
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        super(bollinger_stochastic_trailing_stop_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)
            self._plot(self.CreateChartArea(), self._stochastic)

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
        atr_value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        atr = atr_value.GetValue[Decimal](None) if self._atr.IsFormed else None
        self._prices.append((candle.HighPrice, candle.LowPrice))
        if len(self._prices) > self.StochasticLength:
            self._prices.pop(0)
        k = None
        if len(self._prices) == self.StochasticLength:
            high = max(v[0] for v in self._prices)
            low = min(v[1] for v in self._prices)
            raw = Decimal(50) if high == low else Decimal(100) * (candle.ClosePrice - low) / (high - low)
            k = self._read(self._stochastic, raw, candle.OpenTime)
        if center is None or spread is None or atr is None or k is None or not self._can_trade():
            return
        if self.Position != 0:
            side = Math.Sign(self.Position)
            if (candle.ClosePrice <= self._stop_price if side > 0 else candle.ClosePrice >= self._stop_price):
                self._move_to(Decimal.Zero)
                return
            self._extreme = max(self._extreme, candle.ClosePrice) if side > 0 else min(self._extreme, candle.ClosePrice)
            candidate = self._extreme - Decimal(side) * atr * self.AtrMultiplier
            self._stop_price = max(self._stop_price, candidate) if side > 0 else min(self._stop_price, candidate)
            return
        if atr <= 0:
            return
        if candle.ClosePrice < center - self.BollingerMultiplier * spread and k < self.Oversold:
            self._planned_distance = atr * self.AtrMultiplier
            self._move_to(self.Volume)
        elif candle.ClosePrice > center + self.BollingerMultiplier * spread and k > self.Overbought:
            self._planned_distance = atr * self.AtrMultiplier
            self._move_to(-self.Volume)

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

    def _on_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position):
            self._entry_price = trade.Trade.TradePrice
            self._reset_entry_levels()
        elif Math.Abs(current) > Math.Abs(self._filled_position):
            self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
            self._reset_entry_levels()
        self._filled_position = current

    def _reset_entry_levels(self):
        self._extreme = self._entry_price
        self._stop_price = self._entry_price - Decimal(Math.Sign(self.Position)) * self._planned_distance

    def CreateClone(self):
        return bollinger_stochastic_trailing_stop_strategy()
