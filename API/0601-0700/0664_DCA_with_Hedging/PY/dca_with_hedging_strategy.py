import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import ExponentialMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class dca_with_hedging_strategy(Strategy):
    """DCA Strategy with Hedging with finalized data and explicit inputs."""

    def __init__(self):
        super(dca_with_hedging_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 50).SetDisplay("EmaLength", "EmaLength calculation length.", "Parameters")
        self._settings["DcaIntervalPercent"] = self.Param("DcaIntervalPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("DcaIntervalPercent", "DcaIntervalPercent threshold.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["InitialPositionSize"] = self.Param("InitialPositionSize", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("InitialPositionSize", "InitialPositionSize threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._ema = None; self._entry_price = self._filled_position = self._last_fill = Decimal(0); self._above = self._below = 0
        self.OwnTradeReceived += self._on_fill
        self.OwnTradeReceived += self._remember_fill

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def DcaIntervalPercent(self):
        return self._settings["DcaIntervalPercent"].Value

    @DcaIntervalPercent.setter
    def DcaIntervalPercent(self, value):
        self._settings["DcaIntervalPercent"].Value = value

    @property
    def TakeProfitPercent(self):
        return self._settings["TakeProfitPercent"].Value

    @TakeProfitPercent.setter
    def TakeProfitPercent(self, value):
        self._settings["TakeProfitPercent"].Value = value

    @property
    def InitialPositionSize(self):
        return self._settings["InitialPositionSize"].Value

    @InitialPositionSize.setter
    def InitialPositionSize(self, value):
        self._settings["InitialPositionSize"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(dca_with_hedging_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._ema = None; self._entry_price = self._filled_position = self._last_fill = Decimal(0); self._above = self._below = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.EmaLength < 1 or not (0 < self.DcaIntervalPercent < 100) or self.TakeProfitPercent <= 0 or self.InitialPositionSize <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema = ExponentialMovingAverage(); self._ema.Length = self.EmaLength
        super(dca_with_hedging_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)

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
        ema = self._read(self._ema, candle.ClosePrice, candle.OpenTime)
        if ema is None: return
        self._above = self._above + 1 if candle.ClosePrice > ema else 0; self._below = self._below + 1 if candle.ClosePrice < ema else 0
        if not self._can_trade(): return
        if self.Position != 0:
            sign = Decimal(Math.Sign(self.Position))
            profit = candle.ClosePrice >= self._entry_price * (Decimal(1) + self.TakeProfitPercent / Decimal(100)) if sign > 0 else candle.ClosePrice <= self._entry_price * (Decimal(1) - self.TakeProfitPercent / Decimal(100))
            if profit: self._move_to(Decimal(0)); return
            adverse = candle.ClosePrice <= self._last_fill * (Decimal(1) - self.DcaIntervalPercent / Decimal(100)) if sign > 0 else candle.ClosePrice >= self._last_fill * (Decimal(1) + self.DcaIntervalPercent / Decimal(100))
            if adverse: self._move_to(self.Position + sign * self.InitialPositionSize)
            return
        if self._above >= 3: self._move_to(self.InitialPositionSize)
        elif self._below >= 3: self._move_to(-self.InitialPositionSize)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _read(self, indicator, value, time):
        observation = DecimalIndicatorValue(indicator, value, time)
        observation.IsFinal = True
        result = indicator.Process(observation)
        return result.GetValue[Decimal](None) if indicator.IsFormed and not result.IsEmpty else None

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
        elif Math.Abs(current) > Math.Abs(self._filled_position):
            self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        self._filled_position = current

    def _remember_fill(self, subscription, trade):
        if self.Position != 0: self._last_fill = trade.Trade.TradePrice


    def CreateClone(self):
        return dca_with_hedging_strategy()
