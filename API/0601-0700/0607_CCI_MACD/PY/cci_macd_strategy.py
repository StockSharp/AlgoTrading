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
from StockSharp.Algo.Indicators import CommodityChannelIndex, ExponentialMovingAverage, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class cci_macd_strategy(Strategy):
    """CCI MACD"""

    def __init__(self):
        super(cci_macd_strategy, self).__init__()
        self._settings = {}
        self._settings["CciLength"] = self.Param("CciLength", 20).SetDisplay("CciLength", "Typical-price CCI window.", "Parameters")
        self._settings["MacdFast"] = self.Param("MacdFast", 12).SetDisplay("MacdFast", "Fast close EMA for MACD.", "Parameters")
        self._settings["MacdSlow"] = self.Param("MacdSlow", 26).SetDisplay("MacdSlow", "Slow close EMA for MACD.", "Parameters")
        self._settings["EmaFastLength"] = self.Param("EmaFastLength", 125).SetDisplay("EmaFastLength", "First trend EMA.", "Parameters")
        self._settings["EmaSlowLength"] = self.Param("EmaSlowLength", 750).SetDisplay("EmaSlowLength", "Second trend EMA.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "Wilder ATR length.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "Outer distance around the fast trend EMA.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._cci = self._macd_fast = self._macd_slow = self._trend_fast = self._trend_slow = self._atr = None
        self._previous_cci = None

    @property
    def CciLength(self):
        return self._settings["CciLength"].Value

    @CciLength.setter
    def CciLength(self, value):
        self._settings["CciLength"].Value = value

    @property
    def MacdFast(self):
        return self._settings["MacdFast"].Value

    @MacdFast.setter
    def MacdFast(self, value):
        self._settings["MacdFast"].Value = value

    @property
    def MacdSlow(self):
        return self._settings["MacdSlow"].Value

    @MacdSlow.setter
    def MacdSlow(self, value):
        self._settings["MacdSlow"].Value = value

    @property
    def EmaFastLength(self):
        return self._settings["EmaFastLength"].Value

    @EmaFastLength.setter
    def EmaFastLength(self, value):
        self._settings["EmaFastLength"].Value = value

    @property
    def EmaSlowLength(self):
        return self._settings["EmaSlowLength"].Value

    @EmaSlowLength.setter
    def EmaSlowLength(self, value):
        self._settings["EmaSlowLength"].Value = value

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
        super(cci_macd_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._cci = self._macd_fast = self._macd_slow = self._trend_fast = self._trend_slow = self._atr = None
        self._previous_cci = None

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.CciLength < 2 or self.MacdFast < 1 or self.MacdSlow <= self.MacdFast or self.EmaFastLength < 1 or self.EmaSlowLength <= self.EmaFastLength or self.AtrLength < 1 or self.AtrMultiplier <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._cci = CommodityChannelIndex(); self._cci.Length = self.CciLength
        self._macd_fast = ExponentialMovingAverage(); self._macd_fast.Length = self.MacdFast
        self._macd_slow = ExponentialMovingAverage(); self._macd_slow.Length = self.MacdSlow
        self._trend_fast = ExponentialMovingAverage(); self._trend_fast.Length = self.EmaFastLength
        self._trend_slow = ExponentialMovingAverage(); self._trend_slow.Length = self.EmaSlowLength
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        super(cci_macd_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._trend_fast)
            self._plot(area, self._trend_slow)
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
        result = self._cci.Process(CandleIndicatorValue(self._cci, candle)); cci = result.GetValue[Decimal](None) if self._cci.IsFormed and not result.IsEmpty else None
        prior = self._previous_cci; self._previous_cci = cci
        mf = self._read(self._macd_fast, candle.ClosePrice, candle.OpenTime); ml = self._read(self._macd_slow, candle.ClosePrice, candle.OpenTime)
        fast = self._read(self._trend_fast, candle.ClosePrice, candle.OpenTime); slow = self._read(self._trend_slow, candle.ClosePrice, candle.OpenTime)
        result = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        if not self._can_trade() or not self._atr.IsFormed or cci is None or prior is None or mf is None or ml is None or fast is None or slow is None: return
        atr = result.GetValue[Decimal](None)
        if prior <= 0 and cci > 0 and mf > ml and candle.ClosePrice > fast and candle.ClosePrice > slow and candle.ClosePrice < fast + self.AtrMultiplier * atr: self._move_to(self.Volume)
        elif prior >= 0 and cci < 0 and mf < ml and candle.ClosePrice < fast and candle.ClosePrice < slow and candle.ClosePrice > fast - self.AtrMultiplier * atr: self._move_to(-self.Volume)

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
        return cci_macd_strategy()
