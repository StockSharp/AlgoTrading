import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import AverageTrueRange, CandleIndicatorValue

class buy_sell_renko_based_strategy(Strategy):
    """Trades completed close-path Renko bricks sized by the preceding formed ATR, with two-brick reversals."""

    def __init__(self):
        super(buy_sell_renko_based_strategy, self).__init__()
        self._settings = {}
        self._settings["AtrLength"] = self.Param("AtrLength", 10).SetDisplay("AtrLength", "Wilder ATR length used to size the next source interval's bricks.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candles; Renko decisions are independent of their colour.", "Parameters")
        self._atr = None
        self._previous_atr = self._anchor = None
        self._direction = 0
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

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
        super(buy_sell_renko_based_strategy, self).OnReseted()
        self._atr = None
        self._previous_atr = self._anchor = None
        self._direction = 0
        self._last_time = DateTime.MinValue
        self._pending = None

    def OnStarted2(self, time):
        if self.AtrLength <= 0 or not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise InvalidOperationException("Positive ATR length and a positive source time-frame interval are required.")
        self._atr = AverageTrueRange()
        self._atr.Length = self.AtrLength
        super(buy_sell_renko_based_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawIndicator(area, self._atr)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        before = self._previous_atr
        value = self._atr.Process(CandleIndicatorValue(self._atr, candle))
        self._previous_atr = value.GetValue[Decimal](None) if self._atr.IsFormed else None
        if before is None or before <= 0:
            return
        size = before
        if self._anchor is None:
            self._anchor = candle.ClosePrice
            return
        emitted = False
        if self._direction >= 0 and candle.ClosePrice <= self._anchor - Decimal(2 if self._direction > 0 else 1) * size:
            self._anchor -= Decimal(2 if self._direction > 0 else 1) * size
            self._direction = -1
            emitted = True
        elif self._direction <= 0 and candle.ClosePrice >= self._anchor + Decimal(2 if self._direction < 0 else 1) * size:
            self._anchor += Decimal(2 if self._direction < 0 else 1) * size
            self._direction = 1
            emitted = True
        distance = (candle.ClosePrice - self._anchor) * Decimal(self._direction)
        if self._direction != 0 and distance >= size:
            self._anchor += Decimal(self._direction) * (distance - Decimal.Remainder(distance, size))
            emitted = True
        if not emitted or not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        change = Decimal(self._direction) * self.Volume - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return buy_sell_renko_based_strategy()
