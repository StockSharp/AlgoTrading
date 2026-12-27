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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class buy_the_dips_trend_strategy(Strategy):
    """Trades fifty/two-hundred EMA crossings with full target reversals and actual percentage protection."""

    def __init__(self):
        super(buy_the_dips_trend_strategy, self).__init__()
        self._settings = {}
        self._settings["FastEmaPeriod"] = self.Param("FastEmaPeriod", 50).SetDisplay("FastEmaPeriod", "Fast close EMA period.", "Parameters")
        self._settings["SlowEmaPeriod"] = self.Param("SlowEmaPeriod", 200).SetDisplay("SlowEmaPeriod", "Slower close EMA period.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("0.7", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "Native actual-entry profit percentage; zero disables it.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "Native actual-entry stop percentage; zero disables it.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._fast = self._slow = None
        self._previous_fast = self._previous_slow = None

    @property
    def FastEmaPeriod(self):
        return self._settings["FastEmaPeriod"].Value

    @FastEmaPeriod.setter
    def FastEmaPeriod(self, value):
        self._settings["FastEmaPeriod"].Value = value

    @property
    def SlowEmaPeriod(self):
        return self._settings["SlowEmaPeriod"].Value

    @SlowEmaPeriod.setter
    def SlowEmaPeriod(self, value):
        self._settings["SlowEmaPeriod"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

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
        super(buy_the_dips_trend_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._fast = self._slow = None
        self._previous_fast = self._previous_slow = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.FastEmaPeriod < 1 or self.SlowEmaPeriod <= self.FastEmaPeriod or self.TakeProfitPercent < 0 or self.StopLossPercent < 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._fast = ExponentialMovingAverage()
        self._fast.Length = self.FastEmaPeriod
        self._slow = ExponentialMovingAverage()
        self._slow.Length = self.SlowEmaPeriod
        super(buy_the_dips_trend_strategy, self).OnStarted2(time)
        self.StartProtection(Unit(self.TakeProfitPercent, UnitTypes.Percent) if self.TakeProfitPercent > 0 else Unit(),
                             Unit(self.StopLossPercent, UnitTypes.Percent) if self.StopLossPercent > 0 else Unit(), useMarketOrders=True)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)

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
        fast = self._read(self._fast, candle.ClosePrice, candle.OpenTime)
        slow = self._read(self._slow, candle.ClosePrice, candle.OpenTime)
        previous_fast = self._previous_fast
        previous_slow = self._previous_slow
        self._previous_fast, self._previous_slow = fast, slow
        if fast is None or slow is None or previous_fast is None or previous_slow is None or not self._can_trade():
            return
        if previous_fast <= previous_slow and fast > slow:
            self._move_to(self.Volume)
        elif previous_fast >= previous_slow and fast < slow:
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

    def CreateClone(self):
        return buy_the_dips_trend_strategy()
