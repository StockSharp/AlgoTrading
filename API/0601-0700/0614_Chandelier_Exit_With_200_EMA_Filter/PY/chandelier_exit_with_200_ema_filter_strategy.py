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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class chandelier_exit_with_200_ema_filter_strategy(Strategy):
    """Chandelier Exit with 200 EMA Filter Strategy"""

    def __init__(self):
        super(chandelier_exit_with_200_ema_filter_strategy, self).__init__()
        self._settings = {}
        self._settings["AtrPeriod"] = self.Param("AtrPeriod", 22).SetDisplay("AtrPeriod", "ATR and extremum window.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "ATR Chandelier distance.", "Parameters")
        self._settings["IsCloseExtremums"] = self.Param("IsCloseExtremums", True).SetDisplay("IsCloseExtremums", "Use closes for rolling extremes, otherwise high and low.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 200).SetDisplay("EmaLength", "Trend-confirmation EMA.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._ema = self._atr = None
        self._prices = []
        self._previous_close = self._long_stop = self._short_stop = None
        self._direction = 0

    @property
    def AtrPeriod(self):
        return self._settings["AtrPeriod"].Value

    @AtrPeriod.setter
    def AtrPeriod(self, value):
        self._settings["AtrPeriod"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

    @property
    def IsCloseExtremums(self):
        return self._settings["IsCloseExtremums"].Value

    @IsCloseExtremums.setter
    def IsCloseExtremums(self, value):
        self._settings["IsCloseExtremums"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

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
        super(chandelier_exit_with_200_ema_filter_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._ema = self._atr = None
        self._prices = []
        self._previous_close = self._long_stop = self._short_stop = None
        self._direction = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.AtrPeriod < 1 or self.AtrMultiplier <= 0 or self.EmaLength < 1:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema = ExponentialMovingAverage(); self._ema.Length = self.EmaLength
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrPeriod
        super(chandelier_exit_with_200_ema_filter_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(self.CreateChartArea(), self._atr)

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
        ema = self._read(self._ema, candle.ClosePrice, candle.OpenTime); output = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        previous_close = self._previous_close; self._previous_close = candle.ClosePrice
        self._prices.append((candle.HighPrice, candle.LowPrice, candle.ClosePrice))
        if len(self._prices) > self.AtrPeriod: self._prices.pop(0)
        if not self._atr.IsFormed or len(self._prices) != self.AtrPeriod: return
        distance = self.AtrMultiplier * output.GetValue[Decimal](None)
        pl, ps, prior_direction = self._long_stop, self._short_stop, self._direction
        long_stop = max(v[2] if self.IsCloseExtremums else v[0] for v in self._prices) - distance
        short_stop = min(v[2] if self.IsCloseExtremums else v[1] for v in self._prices) + distance
        if pl is not None and previous_close is not None and previous_close > pl: long_stop = max(long_stop, pl)
        if ps is not None and previous_close is not None and previous_close < ps: short_stop = min(short_stop, ps)
        if ps is not None and candle.ClosePrice > ps: self._direction = 1
        elif pl is not None and candle.ClosePrice < pl: self._direction = -1
        self._long_stop, self._short_stop = long_stop, short_stop
        if not self._can_trade() or ema is None or self._direction == prior_direction or self._direction == 0: return
        self._move_to(self.Volume if self._direction > 0 and candle.ClosePrice > ema else -self.Volume if self._direction < 0 and candle.ClosePrice < ema else Decimal(0))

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
        return chandelier_exit_with_200_ema_filter_strategy()
