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
from StockSharp.Algo.Indicators import SimpleMovingAverage, StandardDeviation, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class bollinger_breakout_direction_strategy(Strategy):
    """Bollinger Breakout Direction"""

    def __init__(self):
        super(bollinger_breakout_direction_strategy, self).__init__()
        self._settings = {}
        self._settings["BollingerLength"] = self.Param("BollingerLength", 20).SetDisplay("BollingerLength", "Population close window.", "Parameters")
        self._settings["BollingerMultiplier"] = self.Param("BollingerMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("BollingerMultiplier", "Band multiplier.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI window.", "Parameters")
        self._settings["RsiMidline"] = self.Param("RsiMidline", Decimal.Parse("50", CultureInfo.InvariantCulture)).SetDisplay("RsiMidline", "RSI breakout midline.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "Fixed stop distance as a percent of actual entry.", "Parameters")
        self._settings["RewardRiskRatio"] = self.Param("RewardRiskRatio", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("RewardRiskRatio", "Profit distance divided by stop distance.", "Parameters")
        self._settings["TradeDirection"] = self.Param[Nullable[Sides]]("TradeDirection", Nullable[Sides]()).SetDisplay("TradeDirection", "Allowed entry side, or both when null.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self.OwnTradeReceived += self._on_fill
        self._average = self._deviation = self._rsi = None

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
    def RsiMidline(self):
        return self._settings["RsiMidline"].Value

    @RsiMidline.setter
    def RsiMidline(self, value):
        self._settings["RsiMidline"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

    @property
    def RewardRiskRatio(self):
        return self._settings["RewardRiskRatio"].Value

    @RewardRiskRatio.setter
    def RewardRiskRatio(self, value):
        self._settings["RewardRiskRatio"].Value = value

    @property
    def TradeDirection(self):
        return self._settings["TradeDirection"].Value

    @TradeDirection.setter
    def TradeDirection(self, value):
        self._settings["TradeDirection"].Value = value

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
        super(bollinger_breakout_direction_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self._average = self._deviation = self._rsi = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.BollingerLength < 2 or self.BollingerMultiplier <= 0 or self.RsiLength < 1 or self.RsiMidline <= 0 or self.RsiMidline >= 100 or self.StopLossPercent <= 0 or self.RewardRiskRatio <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage(); self._average.Length = self.BollingerLength
        self._deviation = StandardDeviation(); self._deviation.Length = self.BollingerLength
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        super(bollinger_breakout_direction_strategy, self).OnStarted2(time)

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
        mean = self._read(self._average, candle.ClosePrice, candle.OpenTime); sd = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        rsi = self._read(self._rsi, candle.ClosePrice, candle.OpenTime)
        if not self._can_trade(): return
        if self.Position != 0:
            if (candle.LowPrice <= self._stop_price or candle.HighPrice >= self._target_price) if self.Position > 0 else (candle.HighPrice >= self._stop_price or candle.LowPrice <= self._target_price): self._move_to(Decimal(0))
            return
        if mean is None or sd is None or rsi is None: return
        if candle.ClosePrice > mean + self.BollingerMultiplier * sd and rsi > self.RsiMidline and self.TradeDirection != Sides.Sell: self._move_to(self.Volume)
        elif candle.ClosePrice < mean - self.BollingerMultiplier * sd and rsi < self.RsiMidline and self.TradeDirection != Sides.Buy: self._move_to(-self.Volume)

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
        distance = self._entry_price * self.StopLossPercent / Decimal(100); side = Decimal(Math.Sign(self.Position))
        self._stop_price = self._entry_price - side * distance
        self._target_price = self._entry_price + side * distance * self.RewardRiskRatio

    def CreateClone(self):
        return bollinger_breakout_direction_strategy()
