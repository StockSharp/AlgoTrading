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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, CommodityChannelIndex, DecimalIndicatorValue, CandleIndicatorValue

class combo_2_20_ema_cci_strategy(Strategy):
    """Combo 2/20 EMA & CCI Strategy"""

    def __init__(self):
        super(combo_2_20_ema_cci_strategy, self).__init__()
        self._settings = {}
        self._settings["FastEmaLength"] = self.Param("FastEmaLength", 2).SetDisplay("FastEmaLength", "Fast EMA length.", "Parameters")
        self._settings["SlowEmaLength"] = self.Param("SlowEmaLength", 20).SetDisplay("SlowEmaLength", "Slow EMA length.", "Parameters")
        self._settings["CciLength"] = self.Param("CciLength", 20).SetDisplay("CciLength", "Typical-price CCI window.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._fast = self._slow = self._cci = None

    @property
    def FastEmaLength(self):
        return self._settings["FastEmaLength"].Value

    @FastEmaLength.setter
    def FastEmaLength(self, value):
        self._settings["FastEmaLength"].Value = value

    @property
    def SlowEmaLength(self):
        return self._settings["SlowEmaLength"].Value

    @SlowEmaLength.setter
    def SlowEmaLength(self, value):
        self._settings["SlowEmaLength"].Value = value

    @property
    def CciLength(self):
        return self._settings["CciLength"].Value

    @CciLength.setter
    def CciLength(self, value):
        self._settings["CciLength"].Value = value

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
        super(combo_2_20_ema_cci_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._fast = self._slow = self._cci = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.FastEmaLength < 1 or self.SlowEmaLength <= self.FastEmaLength or self.CciLength < 2:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._fast = ExponentialMovingAverage(); self._fast.Length = self.FastEmaLength
        self._slow = ExponentialMovingAverage(); self._slow.Length = self.SlowEmaLength
        self._cci = CommodityChannelIndex(); self._cci.Length = self.CciLength
        super(combo_2_20_ema_cci_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._fast)
            self._plot(area, self._slow)
            self._plot(self.CreateChartArea(), self._cci)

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
        fast = self._read(self._fast, candle.ClosePrice, candle.OpenTime); slow = self._read(self._slow, candle.ClosePrice, candle.OpenTime)
        result = self._cci.Process(CandleIndicatorValue(self._cci, candle))
        if not self._can_trade() or not self._cci.IsFormed or result.IsEmpty or fast is None or slow is None: return
        cci = result.GetValue[Decimal](None)
        self._move_to(self.Volume if fast > slow and cci > 0 else -self.Volume if fast < slow and cci < 0 else Decimal(0))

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
        return combo_2_20_ema_cci_strategy()
