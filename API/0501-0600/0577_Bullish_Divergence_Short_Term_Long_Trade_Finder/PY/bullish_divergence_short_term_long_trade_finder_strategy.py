import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy
from StockSharp.Algo.Indicators import RelativeStrengthIndex, DecimalIndicatorValue

class bullish_divergence_short_term_long_trade_finder_strategy(Strategy):
    """Long-only confirmed price/RSI divergence with completed-hour confirmation and actual percent-stop protection."""

    def __init__(self):
        super(bullish_divergence_short_term_long_trade_finder_strategy, self).__init__()
        self._settings = {}
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI length on finished base closes.", "Parameters")
        self._settings["HourlyRsiLength"] = self.Param("HourlyRsiLength", 14).SetDisplay("HourlyRsiLength", "Wilder RSI length on fully completed UTC hours.", "Parameters")
        self._settings["PivotLeft"] = self.Param("PivotLeft", 2).SetDisplay("PivotLeft", "Strict pivot neighbors before the extremum.", "Parameters")
        self._settings["PivotRight"] = self.Param("PivotRight", 2).SetDisplay("PivotRight", "Finished confirmation bars after the extremum.", "Parameters")
        self._settings["MinPivotBars"] = self.Param("MinPivotBars", 5).SetDisplay("MinPivotBars", "Inclusive minimum separation between same-kind confirmed pivots.", "Parameters")
        self._settings["MaxPivotBars"] = self.Param("MaxPivotBars", 50).SetDisplay("MaxPivotBars", "Inclusive maximum separation between same-kind confirmed pivots.", "Parameters")
        self._settings["RsiBullConditionMin"] = self.Param("RsiBullConditionMin", Decimal(40)).SetDisplay("RsiBullConditionMin", "Exclusive upper bound on the RSI of the confirmed lower pivot.", "Parameters")
        self._settings["RsiHourEntryThreshold"] = self.Param("RsiHourEntryThreshold", Decimal(40)).SetDisplay("RsiHourEntryThreshold", "Exclusive upper bound on the last fully completed hourly RSI.", "Parameters")
        self._settings["SellWhenRsi"] = self.Param("SellWhenRsi", Decimal(70)).SetDisplay("SellWhenRsi", "A held long exits when base RSI exceeds this level.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal(2)).SetDisplay("StopLossPercent", "Native percentage stop from actual filled entry; zero disables it.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Positive source interval dividing one hour.", "Parameters")
        self._rsi = self._hourly_rsi = None
        self._window = []
        self._previous_low = self._previous_high = None
        self._last_time = DateTime.MinValue
        self._hour_bucket = None
        self._hour_count = 0
        self._index = -1
        self._hour_value = None
        self._pending = None
        self.OrderRegistering += self._remember_order

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def HourlyRsiLength(self):
        return self._settings["HourlyRsiLength"].Value

    @HourlyRsiLength.setter
    def HourlyRsiLength(self, value):
        self._settings["HourlyRsiLength"].Value = value

    @property
    def PivotLeft(self):
        return self._settings["PivotLeft"].Value

    @PivotLeft.setter
    def PivotLeft(self, value):
        self._settings["PivotLeft"].Value = value

    @property
    def PivotRight(self):
        return self._settings["PivotRight"].Value

    @PivotRight.setter
    def PivotRight(self, value):
        self._settings["PivotRight"].Value = value

    @property
    def MinPivotBars(self):
        return self._settings["MinPivotBars"].Value

    @MinPivotBars.setter
    def MinPivotBars(self, value):
        self._settings["MinPivotBars"].Value = value

    @property
    def MaxPivotBars(self):
        return self._settings["MaxPivotBars"].Value

    @MaxPivotBars.setter
    def MaxPivotBars(self, value):
        self._settings["MaxPivotBars"].Value = value

    @property
    def RsiBullConditionMin(self):
        return self._settings["RsiBullConditionMin"].Value

    @RsiBullConditionMin.setter
    def RsiBullConditionMin(self, value):
        self._settings["RsiBullConditionMin"].Value = value

    @property
    def RsiHourEntryThreshold(self):
        return self._settings["RsiHourEntryThreshold"].Value

    @RsiHourEntryThreshold.setter
    def RsiHourEntryThreshold(self, value):
        self._settings["RsiHourEntryThreshold"].Value = value

    @property
    def SellWhenRsi(self):
        return self._settings["SellWhenRsi"].Value

    @SellWhenRsi.setter
    def SellWhenRsi(self, value):
        self._settings["SellWhenRsi"].Value = value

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
        super(bullish_divergence_short_term_long_trade_finder_strategy, self).OnReseted()
        self._rsi = self._hourly_rsi = None
        self._window = []
        self._previous_low = self._previous_high = None
        self._last_time = DateTime.MinValue
        self._hour_bucket = None
        self._hour_count = 0
        self._index = -1
        self._hour_value = None
        self._pending = None

    def OnStarted2(self, time):
        frame = self.CandleType.Arg
        if self.RsiLength <= 0 or self.HourlyRsiLength <= 0 or self.PivotLeft <= 0 or self.PivotRight <= 0 or self.MinPivotBars < 1 or self.MaxPivotBars < self.MinPivotBars or self.StopLossPercent < 0:
            raise InvalidOperationException("Positive RSI and pivot lengths, valid separations and nonnegative protection are required.")
        if not 0 <= self.RsiBullConditionMin <= 100 or not 0 <= self.RsiHourEntryThreshold <= 100 or not 0 <= self.SellWhenRsi <= 100:
            raise InvalidOperationException("RSI thresholds must be within [0,100].")
        if not isinstance(frame, TimeSpan) or frame <= TimeSpan.Zero or TimeSpan.FromHours(1).Ticks % frame.Ticks:
            raise InvalidOperationException("A positive source interval dividing an hour is required.")
        self._rsi = RelativeStrengthIndex()
        self._rsi.Length = self.RsiLength
        self._hourly_rsi = RelativeStrengthIndex()
        self._hourly_rsi.Length = self.HourlyRsiLength
        super(bullish_divergence_short_term_long_trade_finder_strategy, self).OnStarted2(time)
        self.StartProtection(Unit(), Unit(self.StopLossPercent, UnitTypes.Percent) if self.StopLossPercent > 0 else Unit(), useMarketOrders=True)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawIndicator(area, self._rsi)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        self._index += 1
        sample = DecimalIndicatorValue(self._rsi, candle.ClosePrice, candle.OpenTime)
        sample.IsFinal = True
        processed = self._rsi.Process(sample)
        rsi = processed.GetValue[Decimal](None) if self._rsi.IsFormed else None
        frame = self.CandleType.Arg
        hour = TimeSpan.FromHours(1)
        bucket = candle.OpenTime.Ticks // hour.Ticks
        if bucket != self._hour_bucket:
            self._hour_bucket = bucket
            self._hour_count = 0
        self._hour_count += 1
        if self._hour_count == hour.Ticks // frame.Ticks and candle.OpenTime.Add(frame).Ticks % hour.Ticks == 0:
            sample = DecimalIndicatorValue(self._hourly_rsi, candle.ClosePrice, candle.OpenTime)
            sample.IsFinal = True
            processed = self._hourly_rsi.Process(sample)
            if self._hourly_rsi.IsFormed:
                self._hour_value = processed.GetValue[Decimal](None)
        self._window.append((candle.HighPrice, candle.LowPrice, rsi))
        if len(self._window) > self.PivotLeft + self.PivotRight + 1:
            self._window.pop(0)
        bull = bear = False
        if len(self._window) == self.PivotLeft + self.PivotRight + 1:
            center = self._window[self.PivotLeft]
            center_index = self._index - self.PivotRight
            if center[2] is not None:
                neighbors = [value for i, value in enumerate(self._window) if i != self.PivotLeft]
                if all(center[1] < value[1] for value in neighbors):
                    if self._previous_low is not None:
                        index, price, previous_rsi = self._previous_low
                        distance = center_index - index
                        bull = self.MinPivotBars <= distance <= self.MaxPivotBars and center[1] < price and center[2] > previous_rsi and center[2] < self.RsiBullConditionMin and candle.ClosePrice < price and self._hour_value is not None and self._hour_value < self.RsiHourEntryThreshold
                    self._previous_low = (center_index, center[1], center[2])
                if all(center[0] > value[0] for value in neighbors):
                    if self._previous_high is not None:
                        index, price, previous_rsi = self._previous_high
                        distance = center_index - index
                        bear = self.MinPivotBars <= distance <= self.MaxPivotBars and center[0] > price and center[2] < previous_rsi
                    self._previous_high = (center_index, center[0], center[2])
        if not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        if self.Position > 0 and (rsi is not None and rsi > self.SellWhenRsi or bear):
            self._move_to(Decimal.Zero)
        elif self.Position == 0 and bull:
            self._move_to(self.Volume)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bullish_divergence_short_term_long_trade_finder_strategy()
