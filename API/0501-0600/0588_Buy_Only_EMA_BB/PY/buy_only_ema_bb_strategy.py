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
from StockSharp.Algo.Indicators import ExponentialMovingAverage, StandardDeviation, DecimalIndicatorValue, CandleIndicatorValue

class buy_only_ema_bb_strategy(Strategy):
    """Long-only EMA entries with a frozen band risk, tightening EMA stop and post-profit re-entry block."""

    def __init__(self):
        super(buy_only_ema_bb_strategy, self).__init__()
        self._settings = {}
        self._settings["EmaLength"] = self.Param("EmaLength", 40).SetDisplay("EmaLength", "Close EMA and population-deviation window length.", "Parameters")
        self._settings["BandDeviation"] = self.Param("BandDeviation", Decimal.Parse("0.7", CultureInfo.InvariantCulture)).SetDisplay("BandDeviation", "Population-deviation distance on either side of the EMA.", "Parameters")
        self._settings["RewardRiskRatio"] = self.Param("RewardRiskRatio", Decimal.Parse("3", CultureInfo.InvariantCulture)).SetDisplay("RewardRiskRatio", "Profit distance as a positive multiple of actual entry-to-initial-stop risk.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._ema = self._deviation = None
        self._entry_price = self._filled_position = self._initial_stop = self._stop_price = self._target_price = Decimal.Zero
        self._is_blocked = self._is_trail_active = False
        self.OwnTradeReceived += self._on_fill

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def BandDeviation(self):
        return self._settings["BandDeviation"].Value

    @BandDeviation.setter
    def BandDeviation(self, value):
        self._settings["BandDeviation"].Value = value

    @property
    def RewardRiskRatio(self):
        return self._settings["RewardRiskRatio"].Value

    @RewardRiskRatio.setter
    def RewardRiskRatio(self, value):
        self._settings["RewardRiskRatio"].Value = value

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
        super(buy_only_ema_bb_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._ema = self._deviation = None
        self._entry_price = self._filled_position = self._initial_stop = self._stop_price = self._target_price = Decimal.Zero
        self._is_blocked = self._is_trail_active = False

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.EmaLength < 2 or self.BandDeviation <= 0 or self.RewardRiskRatio <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._ema = ExponentialMovingAverage()
        self._ema.Length = self.EmaLength
        self._deviation = StandardDeviation()
        self._deviation.Length = self.EmaLength
        super(buy_only_ema_bb_strategy, self).OnStarted2(time)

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
        average = self._read(self._ema, candle.ClosePrice, candle.OpenTime)
        spread = self._read(self._deviation, candle.ClosePrice, candle.OpenTime)
        if average is None or spread is None or not self._can_trade():
            return
        if self._is_blocked and candle.ClosePrice < average:
            self._is_blocked = False
        if self.Position > 0:
            if candle.LowPrice <= self._stop_price:
                self._move_to(Decimal.Zero)
                return
            if candle.HighPrice >= self._target_price:
                self._is_blocked = True
                self._move_to(Decimal.Zero)
                return
            if candle.ClosePrice > average + self.BandDeviation * spread:
                self._is_trail_active = True
            if self._is_trail_active:
                self._stop_price = max(self._stop_price, average)
            return
        if self.Position == 0 and not self._is_blocked and spread > 0 and candle.ClosePrice > average:
            self._initial_stop = average - self.BandDeviation * spread
            self._is_trail_active = False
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
        self._stop_price = self._initial_stop
        self._target_price = self._entry_price + self.RewardRiskRatio * max(Decimal.Zero, self._entry_price - self._initial_stop)

    def CreateClone(self):
        return buy_only_ema_bb_strategy()
