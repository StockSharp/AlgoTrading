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
from StockSharp.Algo.Indicators import SimpleMovingAverage, ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class consecutive_bars_above_below_ema_buy_the_dip_strategy(Strategy):
    """Consecutive Bars Above Below EMA Buy The Dip"""

    def __init__(self):
        super(consecutive_bars_above_below_ema_buy_the_dip_strategy, self).__init__()
        self._settings = {}
        self._settings["AverageLength"] = self.Param("AverageLength", 20).SetDisplay("AverageLength", "Close moving-average length.", "Parameters")
        self._settings["ConsecutiveBars"] = self.Param("ConsecutiveBars", 3).SetDisplay("ConsecutiveBars", "Required consecutive closes strictly below the average.", "Parameters")
        self._settings["IsEma"] = self.Param("IsEma", True).SetDisplay("IsEma", "Use EMA rather than SMA.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = None
        self._previous_high = None
        self._below = 0

    @property
    def AverageLength(self):
        return self._settings["AverageLength"].Value

    @AverageLength.setter
    def AverageLength(self, value):
        self._settings["AverageLength"].Value = value

    @property
    def ConsecutiveBars(self):
        return self._settings["ConsecutiveBars"].Value

    @ConsecutiveBars.setter
    def ConsecutiveBars(self, value):
        self._settings["ConsecutiveBars"].Value = value

    @property
    def IsEma(self):
        return self._settings["IsEma"].Value

    @IsEma.setter
    def IsEma(self, value):
        self._settings["IsEma"].Value = value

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
        super(consecutive_bars_above_below_ema_buy_the_dip_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = None
        self._previous_high = None
        self._below = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.AverageLength < 1 or self.ConsecutiveBars < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = ExponentialMovingAverage() if self.IsEma else SimpleMovingAverage(); self._average.Length = self.AverageLength
        super(consecutive_bars_above_below_ema_buy_the_dip_strategy, self).OnStarted2(time)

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
        mean = self._read(self._average, candle.ClosePrice, candle.OpenTime); previous_high = self._previous_high; self._previous_high = candle.HighPrice
        if mean is None: return
        self._below = min(self.ConsecutiveBars, self._below + 1) if candle.ClosePrice < mean else 0
        if not self._can_trade(): return
        if self.Position > 0 and previous_high is not None and candle.ClosePrice > previous_high: self._move_to(Decimal(0))
        elif self.Position == 0 and self._below >= self.ConsecutiveBars: self._move_to(self.Volume)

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
        return consecutive_bars_above_below_ema_buy_the_dip_strategy()
