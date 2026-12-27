import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy

class bitcoin_futures_spot_tri_frame_strategy(Strategy):
    """Trades only when the population spread Z-scores of three complete UTC timeframes agree."""

    def __init__(self):
        super(bitcoin_futures_spot_tri_frame_strategy, self).__init__()
        self._settings = {}
        self._settings["SpotSecurity"] = self.Param[Security]("SpotSecurity", None).SetDisplay("SpotSecurity", "Distinct BTC spot leg quoted in the same currency as the futures price.", "Parameters")
        self._settings["Length"] = self.Param("Length", 20).SetDisplay("Length", "Population spread window for each independently completed timeframe.", "Parameters")
        self._settings["ZThreshold"] = self.Param("ZThreshold", Decimal.One).SetDisplay("ZThreshold", "Strict common absolute spread Z-score threshold.", "Parameters")
        self._settings["SecondTimeFrame"] = self.Param("SecondTimeFrame", TimeSpan.FromMinutes(5)).SetDisplay("SecondTimeFrame", "Second complete UTC timeframe, an integral source-frame multiple.", "Parameters")
        self._settings["ThirdTimeFrame"] = self.Param("ThirdTimeFrame", TimeSpan.FromMinutes(15)).SetDisplay("ThirdTimeFrame", "Third complete UTC timeframe, longer than the second.", "Parameters")
        self._settings["HoldDays"] = self.Param("HoldDays", 5).SetDisplay("HoldDays", "Maximum calendar days from the first actual entry fill.", "Parameters")
        self._settings["TakeProfitPercent"] = self.Param("TakeProfitPercent", Decimal.Zero).SetDisplay("TakeProfitPercent", "Optional native entry-price percentage take profit; zero disables it.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Zero).SetDisplay("StopLossPercent", "Optional native entry-price percentage stop loss; zero disables it.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Identical finished time-frame candles for both price legs.", "Parameters")
        self._future_closes = {}
        self._spot_closes = {}
        self._windows = [[], [], []]
        self._scores = [None, None, None]
        self._buckets = [None, None, None]
        self._counts = [0, 0, 0]
        self._last_pair = self._entry_time = self._last_holding_exit = DateTime.MinValue
        self._filled_position = Decimal.Zero
        self._pending = None
        self.OrderRegistering += self._remember_order
        self.OwnTradeReceived += self._on_fill

    @property
    def SpotSecurity(self):
        return self._settings["SpotSecurity"].Value

    @SpotSecurity.setter
    def SpotSecurity(self, value):
        self._settings["SpotSecurity"].Value = value

    @property
    def Length(self):
        return self._settings["Length"].Value

    @Length.setter
    def Length(self, value):
        self._settings["Length"].Value = value

    @property
    def ZThreshold(self):
        return self._settings["ZThreshold"].Value

    @ZThreshold.setter
    def ZThreshold(self, value):
        self._settings["ZThreshold"].Value = value

    @property
    def SecondTimeFrame(self):
        return self._settings["SecondTimeFrame"].Value

    @SecondTimeFrame.setter
    def SecondTimeFrame(self, value):
        self._settings["SecondTimeFrame"].Value = value

    @property
    def ThirdTimeFrame(self):
        return self._settings["ThirdTimeFrame"].Value

    @ThirdTimeFrame.setter
    def ThirdTimeFrame(self, value):
        self._settings["ThirdTimeFrame"].Value = value

    @property
    def HoldDays(self):
        return self._settings["HoldDays"].Value

    @HoldDays.setter
    def HoldDays(self, value):
        self._settings["HoldDays"].Value = value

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

    def _on_fill(self, subscription, trade):
        if self.Position != 0 and Math.Sign(self.Position) != Math.Sign(self._filled_position):
            self._entry_time = trade.Trade.ServerTime
        if self.Position == 0:
            self._entry_time = DateTime.MinValue
        self._filled_position = self.Position

    def GetWorkingSecurities(self):
        if self.Security is None or self.SpotSecurity is None or self.Security.Id.lower() == self.SpotSecurity.Id.lower():
            raise InvalidOperationException("Distinct futures Security and SpotSecurity are required; one price cannot represent both legs.")
        return [(self.Security, self.CandleType), (self.SpotSecurity, self.CandleType)]

    def OnReseted(self):
        super(bitcoin_futures_spot_tri_frame_strategy, self).OnReseted()
        self._future_closes.clear()
        self._spot_closes.clear()
        self._windows = [[], [], []]
        self._scores = [None, None, None]
        self._buckets = [None, None, None]
        self._counts = [0, 0, 0]
        self._last_pair = self._entry_time = self._last_holding_exit = DateTime.MinValue
        self._filled_position = Decimal.Zero
        self._pending = None

    def OnStarted2(self, time):
        self.GetWorkingSecurities()
        frame = self.CandleType.Arg
        if not isinstance(frame, TimeSpan) or frame <= TimeSpan.Zero:
            raise InvalidOperationException("A positive source timeframe is required.")
        if self.Length < 2 or self.ZThreshold <= 0 or self.HoldDays <= 0 or self.TakeProfitPercent < 0 or self.StopLossPercent < 0:
            raise InvalidOperationException("A formed window, positive threshold and holding limit, and nonnegative protection are required.")
        if self.SecondTimeFrame <= frame or self.ThirdTimeFrame <= self.SecondTimeFrame or self.SecondTimeFrame.Ticks % frame.Ticks or self.ThirdTimeFrame.Ticks % frame.Ticks:
            raise InvalidOperationException("Three ordered integral timeframes are required.")
        super(bitcoin_futures_spot_tri_frame_strategy, self).OnStarted2(time)
        self.StartProtection(Unit(self.TakeProfitPercent, UnitTypes.Percent) if self.TakeProfitPercent > 0 else Unit(),
                             Unit(self.StopLossPercent, UnitTypes.Percent) if self.StopLossPercent > 0 else Unit(), useMarketOrders=True)
        futures = self.SubscribeCandles(self.CandleType, True, self.Security)
        futures.Bind(lambda candle: self._process_leg(candle, self._future_closes)).Start()
        self.SubscribeCandles(self.CandleType, True, self.SpotSecurity).Bind(lambda candle: self._process_leg(candle, self._spot_closes)).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, futures)
            self.DrawOwnTrades(area)

    def _process_leg(self, candle, closes):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_pair:
            return
        if candle.ClosePrice <= 0:
            raise InvalidOperationException("Both leg closes must be positive.")
        # Calendar risk remains actionable when the observed spot feed stops.
        if closes is self._future_closes and self.Position != 0 and candle.OpenTime.Add(self.CandleType.Arg) >= self._entry_time.AddDays(self.HoldDays) and self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed)):
            self._last_holding_exit = candle.OpenTime
            self._move_to(Decimal.Zero)
        closes[candle.OpenTime] = candle.ClosePrice
        if candle.OpenTime in self._future_closes and candle.OpenTime in self._spot_closes:
            future = self._future_closes[candle.OpenTime]
            spot = self._spot_closes[candle.OpenTime]
            self._last_pair = candle.OpenTime
            for key in list(self._future_closes):
                if key <= self._last_pair:
                    del self._future_closes[key]
            for key in list(self._spot_closes):
                if key <= self._last_pair:
                    del self._spot_closes[key]
            self._process_pair(candle.OpenTime, future, spot)
        if len(closes) > 1024:
            del closes[min(closes)]

    def _process_pair(self, open_time, future, spot):
        frame = self.CandleType.Arg
        close_time = open_time.Add(frame)
        periods = [frame.Ticks, self.SecondTimeFrame.Ticks, self.ThirdTimeFrame.Ticks]
        spread = future - spot
        for i, ticks in enumerate(periods):
            bucket = open_time.Ticks // ticks
            if self._buckets[i] != bucket:
                self._buckets[i] = bucket
                self._counts[i] = 0
            self._counts[i] += 1
            if self._counts[i] != ticks // frame.Ticks or close_time.Ticks % ticks != 0:
                continue
            values = self._windows[i]
            values.append(spread)
            if len(values) > self.Length:
                values.pop(0)
            self._scores[i] = None
            if len(values) != self.Length:
                continue
            mean = sum(values, Decimal.Zero) / Decimal(self.Length)
            variance = sum(((value - mean) * (value - mean) for value in values), Decimal.Zero) / Decimal(self.Length)
            deviation = Convert.ToDecimal(Math.Sqrt(float(variance)))
            if deviation > 0:
                self._scores[i] = (spread - mean) / deviation
        if open_time == self._last_holding_exit or not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        if self.Position != 0 and close_time >= self._entry_time.AddDays(self.HoldDays):
            self._move_to(Decimal.Zero)
        elif all(value is not None and value > self.ZThreshold for value in self._scores):
            self._move_to(self.Volume)
        elif all(value is not None and value < -self.ZThreshold for value in self._scores):
            self._move_to(-self.Volume)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bitcoin_futures_spot_tri_frame_strategy()
