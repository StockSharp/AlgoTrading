import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import CommodityChannelIndex, ExponentialMovingAverage, RelativeStrengthIndex, DecimalIndicatorValue, CandleIndicatorValue

class divergence_for_many_indicators_v4_strategy(Strategy):
    """Divergence for Many Indicators v4 trading rules."""

    def __init__(self):
        super(divergence_for_many_indicators_v4_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(5))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["PivotLeft"] = self.Param("PivotLeft", 5).SetDisplay("PivotLeft", "PivotLeft calculation length.", "Parameters")
        self._settings["PivotRight"] = self.Param("PivotRight", 5).SetDisplay("PivotRight", "PivotRight calculation length.", "Parameters")
        self._settings["MinDivergence"] = self.Param("MinDivergence", 2).SetDisplay("MinDivergence", "MinDivergence calculation length.", "Parameters")
        self._settings["RsiPeriod"] = self.Param("RsiPeriod", 14).SetDisplay("RsiPeriod", "RsiPeriod calculation length.", "Parameters")
        self._settings["MacdFastPeriod"] = self.Param("MacdFastPeriod", 12).SetDisplay("MacdFastPeriod", "MacdFastPeriod calculation length.", "Parameters")
        self._settings["MacdSlowPeriod"] = self.Param("MacdSlowPeriod", 26).SetDisplay("MacdSlowPeriod", "MacdSlowPeriod calculation length.", "Parameters")
        self._settings["MacdSignalPeriod"] = self.Param("MacdSignalPeriod", 9).SetDisplay("MacdSignalPeriod", "MacdSignalPeriod calculation length.", "Parameters")
        self._settings["StochasticPeriod"] = self.Param("StochasticPeriod", 14).SetDisplay("StochasticPeriod", "StochasticPeriod calculation length.", "Parameters")
        self._settings["CciPeriod"] = self.Param("CciPeriod", 20).SetDisplay("CciPeriod", "CciPeriod calculation length.", "Parameters")
        self._settings["MomentumPeriod"] = self.Param("MomentumPeriod", 10).SetDisplay("MomentumPeriod", "MomentumPeriod calculation length.", "Parameters")
        self._settings["MfiPeriod"] = self.Param("MfiPeriod", 14).SetDisplay("MfiPeriod", "MfiPeriod calculation length.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Parse("4", CultureInfo.InvariantCulture)).SetDisplay("TakeProfitPercent", "TakeProfitPercent threshold.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "StopLossPercent threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_close = self._previous_typical = None; self._obv = Decimal(0)
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self.OwnTradeReceived += self._track_fill
        self._pivots = []; self._last_low = self._last_high = None; self._pivot_index = 0

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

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
    def MinDivergence(self):
        return self._settings["MinDivergence"].Value

    @MinDivergence.setter
    def MinDivergence(self, value):
        self._settings["MinDivergence"].Value = value

    @property
    def RsiPeriod(self):
        return self._settings["RsiPeriod"].Value

    @RsiPeriod.setter
    def RsiPeriod(self, value):
        self._settings["RsiPeriod"].Value = value

    @property
    def MacdFastPeriod(self):
        return self._settings["MacdFastPeriod"].Value

    @MacdFastPeriod.setter
    def MacdFastPeriod(self, value):
        self._settings["MacdFastPeriod"].Value = value

    @property
    def MacdSlowPeriod(self):
        return self._settings["MacdSlowPeriod"].Value

    @MacdSlowPeriod.setter
    def MacdSlowPeriod(self, value):
        self._settings["MacdSlowPeriod"].Value = value

    @property
    def MacdSignalPeriod(self):
        return self._settings["MacdSignalPeriod"].Value

    @MacdSignalPeriod.setter
    def MacdSignalPeriod(self, value):
        self._settings["MacdSignalPeriod"].Value = value

    @property
    def StochasticPeriod(self):
        return self._settings["StochasticPeriod"].Value

    @StochasticPeriod.setter
    def StochasticPeriod(self, value):
        self._settings["StochasticPeriod"].Value = value

    @property
    def CciPeriod(self):
        return self._settings["CciPeriod"].Value

    @CciPeriod.setter
    def CciPeriod(self, value):
        self._settings["CciPeriod"].Value = value

    @property
    def MomentumPeriod(self):
        return self._settings["MomentumPeriod"].Value

    @MomentumPeriod.setter
    def MomentumPeriod(self, value):
        self._settings["MomentumPeriod"].Value = value

    @property
    def MfiPeriod(self):
        return self._settings["MfiPeriod"].Value

    @MfiPeriod.setter
    def MfiPeriod(self, value):
        self._settings["MfiPeriod"].Value = value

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

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(divergence_for_many_indicators_v4_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_close = self._previous_typical = None; self._obv = Decimal(0)
        self._indicators = {}
        self._windows = {}
        self._entry_price = self._filled_position = self._best_price = Decimal(0)
        self._pivots = []; self._last_low = self._last_high = None; self._pivot_index = 0

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.RsiPeriod, self.MacdFastPeriod, self.MacdSignalPeriod, self.PivotLeft, self.PivotRight) < 1 or self.MacdSlowPeriod <= self.MacdFastPeriod or not 1 <= self.MinDivergence <= 7 or min(self.StochasticPeriod, self.CciPeriod, self.MomentumPeriod, self.MfiPeriod) < 1 or min(self.TakeProfitPercent, self.StopLossPercent) <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(divergence_for_many_indicators_v4_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)

    def _process(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        fast = self._ema("macdFast", self.MacdFastPeriod, candle.ClosePrice, candle.OpenTime); slow = self._ema("macdSlow", self.MacdSlowPeriod, candle.ClosePrice, candle.OpenTime)
        signal_ma = self._ema("macdSignal", self.MacdSignalPeriod, fast - slow, candle.OpenTime) if fast is not None and slow is not None else None
        rsi = self._rsi("rsi", self.RsiPeriod, candle.ClosePrice, candle.OpenTime)
        highs = self._window("high", candle.HighPrice, self.StochasticPeriod); lows = self._window("low", candle.LowPrice, self.StochasticPeriod); momentum = self._window("momentum", candle.ClosePrice, self.MomentumPeriod + 1)
        cci = self._read_candle(self._indicator("cci", CommodityChannelIndex, self.CciPeriod), candle)
        typical = (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / Decimal(3)
        positive = self._window("positiveMoney", typical * candle.TotalVolume if self._previous_typical is not None and self._previous_typical < typical else Decimal(0), self.MfiPeriod); negative = self._window("negativeMoney", typical * candle.TotalVolume if self._previous_typical is not None and self._previous_typical > typical else Decimal(0), self.MfiPeriod)
        if self._previous_close is not None: self._obv += Math.Sign(candle.ClosePrice - self._previous_close) * candle.TotalVolume
        self._previous_close = candle.ClosePrice; self._previous_typical = typical
        if any(v is None for v in (signal_ma, rsi, cci)) or len(highs) < self.StochasticPeriod or len(momentum) < self.MomentumPeriod + 1 or len(positive) < self.MfiPeriod: return
        price_range = max(highs) - min(lows); stoch = Decimal(50) if price_range == 0 else Decimal(100) * (candle.ClosePrice - min(lows)) / price_range
        money = sum(positive, Decimal(0)) + sum(negative, Decimal(0)); mfi = Decimal(50) if money == 0 else Decimal(100) * sum(positive, Decimal(0)) / money
        direction = self._divergence(candle, [rsi, fast - slow - signal_ma, stoch, cci, candle.ClosePrice - momentum[0], self._obv, mfi], self.PivotLeft, self.PivotRight, 1, 2147483647, self.MinDivergence, False)
        if not self._can_trade(): return
        if self._risk(candle.ClosePrice, self._entry_price * self.StopLossPercent / Decimal(100), self._entry_price * self.TakeProfitPercent / Decimal(100), Decimal(0)): self._move_to(Decimal(0))
        elif direction > 0 and self.Position <= 0: self._move_to(self.Volume)
        elif direction < 0 and self.Position >= 0: self._move_to(-self.Volume)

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

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _ema(self, key, length, value, time):
        return self._read(self._indicator(key, ExponentialMovingAverage, length), value, time)

    def _rsi(self, key, length, value, time):
        return self._read(self._indicator(key, RelativeStrengthIndex, length), value, time)

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def _window(self, key, value, length):
        values = self._windows.setdefault(key, [])
        values.append(value)
        if len(values) > length: values.pop(0)
        return values

    def _track_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position): self._entry_price = trade.Trade.TradePrice
        elif Math.Abs(current) > Math.Abs(self._filled_position): self._entry_price = (self._entry_price * Math.Abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / Math.Abs(current)
        if current != 0 and (Math.Sign(current) != Math.Sign(self._filled_position) or Math.Abs(current) > Math.Abs(self._filled_position)): self._best_price = self._entry_price
        self._filled_position = current

    def _risk(self, price, stop_distance, profit_distance, trailing_distance):
        if self.Position == 0: return False
        direction = Math.Sign(self.Position)
        self._best_price = max(self._best_price, price) if direction > 0 else min(self._best_price, price)
        return (stop_distance > 0 and (price - self._entry_price) * direction <= -stop_distance or profit_distance > 0 and (price - self._entry_price) * direction >= profit_distance or trailing_distance > 0 and (self._best_price - price) * direction >= trailing_distance)

    def _divergence(self, candle, values, left, right, min_range, max_range, confirmations, hidden):
        self._pivots.append((candle, values, self._pivot_index)); self._pivot_index += 1
        if len(self._pivots) > left + right + 1: self._pivots.pop(0)
        if len(self._pivots) < left + right + 1: return 0
        p = self._pivots[left]; signal = 0
        if all(b[0].LowPrice > p[0].LowPrice for i, b in enumerate(self._pivots) if i != left):
            previous = self._last_low
            if previous is not None and min_range <= p[2] - previous[2] <= max_range:
                count = sum(1 for i, v in enumerate(p[1]) if p[0].LowPrice < previous[0].LowPrice and v > previous[1][i] or hidden and p[0].LowPrice > previous[0].LowPrice and v < previous[1][i])
                if count >= confirmations: signal = 1
            self._last_low = p
        if all(b[0].HighPrice < p[0].HighPrice for i, b in enumerate(self._pivots) if i != left):
            previous = self._last_high
            if previous is not None and min_range <= p[2] - previous[2] <= max_range:
                count = sum(1 for i, v in enumerate(p[1]) if p[0].HighPrice > previous[0].HighPrice and v < previous[1][i] or hidden and p[0].HighPrice < previous[0].HighPrice and v > previous[1][i])
                if count >= confirmations and signal == 0: signal = -1
            self._last_high = p
        return signal

    def CreateClone(self):
        return divergence_for_many_indicators_v4_strategy()
