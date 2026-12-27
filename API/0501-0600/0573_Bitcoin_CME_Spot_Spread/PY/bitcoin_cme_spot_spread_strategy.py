import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, TimeSpan, Decimal, Convert, Math, InvalidOperationException
from StockSharp.Messages import DataType, CandleStates, OrderStates
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Strategies import Strategy

class bitcoin_cme_spot_spread_strategy(Strategy):
    """Trades paired futures-minus-spot Bollinger deviations with four cumulative profit levels and a holding limit."""

    def __init__(self):
        super(bitcoin_cme_spot_spread_strategy, self).__init__()
        self._settings = {}
        self._settings["SpotSecurity"] = self.Param[Security]("SpotSecurity", None).SetDisplay("SpotSecurity", "Distinct BTC spot leg quoted in the same currency as the futures price.", "Parameters")
        self._settings["Length"] = self.Param("Length", 20).SetDisplay("Length", "Number of preceding paired spreads in the Bollinger window.", "Parameters")
        self._settings["BandMultiplier"] = self.Param("BandMultiplier", Decimal(2)).SetDisplay("BandMultiplier", "Positive population-deviation band multiplier.", "Parameters")
        self._settings["MaxHoldBars"] = self.Param("MaxHoldBars", 100).SetDisplay("MaxHoldBars", "Matched source bars allowed after the first entry fill.", "Parameters")
        self._settings["TakeProfitStepPercent"] = self.Param("TakeProfitStepPercent", Decimal.One).SetDisplay("TakeProfitStepPercent", "Entry-price percentage step for four cumulative quarter exits.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Identical finished time-frame candles for both price legs.", "Parameters")
        self._future_closes = {}
        self._spot_closes = {}
        self._spreads = []
        self._last_pair = DateTime.MinValue
        self._spread_line = None
        self._bar_index = self._entry_bar = self._stage = 0
        self._entry_price = self._entry_volume = self._filled_position = Decimal.Zero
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
    def BandMultiplier(self):
        return self._settings["BandMultiplier"].Value

    @BandMultiplier.setter
    def BandMultiplier(self, value):
        self._settings["BandMultiplier"].Value = value

    @property
    def MaxHoldBars(self):
        return self._settings["MaxHoldBars"].Value

    @MaxHoldBars.setter
    def MaxHoldBars(self, value):
        self._settings["MaxHoldBars"].Value = value

    @property
    def TakeProfitStepPercent(self):
        return self._settings["TakeProfitStepPercent"].Value

    @TakeProfitStepPercent.setter
    def TakeProfitStepPercent(self, value):
        self._settings["TakeProfitStepPercent"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def _on_fill(self, subscription, trade):
        current = self.Position
        if current != 0 and Math.Sign(current) != Math.Sign(self._filled_position):
            self._entry_price = trade.Trade.TradePrice
            self._entry_volume = abs(current)
            self._entry_bar = self._bar_index
            self._stage = 0
        elif abs(current) > abs(self._filled_position):
            self._entry_price = (self._entry_price * abs(self._filled_position) + trade.Trade.TradePrice * trade.Trade.TradeVolume) / abs(current)
            self._entry_volume = abs(current)
        self._filled_position = current

    def GetWorkingSecurities(self):
        if self.Security is None or self.SpotSecurity is None or self.Security.Id.lower() == self.SpotSecurity.Id.lower():
            raise InvalidOperationException("Distinct futures Security and SpotSecurity are required; one price cannot represent both legs.")
        return [(self.Security, self.CandleType), (self.SpotSecurity, self.CandleType)]

    def OnReseted(self):
        super(bitcoin_cme_spot_spread_strategy, self).OnReseted()
        self._future_closes.clear()
        self._spot_closes.clear()
        self._spreads = []
        self._last_pair = DateTime.MinValue
        self._spread_line = None
        self._bar_index = self._entry_bar = self._stage = 0
        self._entry_price = self._entry_volume = self._filled_position = Decimal.Zero
        self._pending = None

    def OnStarted2(self, time):
        self.GetWorkingSecurities()
        if self.Length < 2 or self.BandMultiplier <= 0 or self.MaxHoldBars <= 0 or self.TakeProfitStepPercent <= 0:
            raise InvalidOperationException("At least two observations and positive band, holding and profit parameters are required.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise InvalidOperationException("A positive time-frame candle interval is required.")
        super(bitcoin_cme_spot_spread_strategy, self).OnStarted2(time)
        futures = self.SubscribeCandles(self.CandleType, True, self.Security)
        futures.Bind(lambda candle: self._process_leg(candle, self._future_closes)).Start()
        self.SubscribeCandles(self.CandleType, True, self.SpotSecurity).Bind(lambda candle: self._process_leg(candle, self._spot_closes)).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, futures)
            self.DrawOwnTrades(area)
            self._spread_line = area.Chart.CreateLineElement()
            self._spread_line.FullTitle = "Futures - spot"
            area.Chart.AddElement(self.CreateChartArea(), self._spread_line)

    def _process_leg(self, candle, closes):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_pair:
            return
        if candle.ClosePrice <= 0:
            raise InvalidOperationException("Both leg closes must be positive.")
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
            self._process_pair(future, spot)
        if len(closes) > 1024:
            del closes[min(closes)]

    def _process_pair(self, future, spot):
        self._bar_index += 1
        spread = future - spot
        if self._spread_line is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(self._last_pair).Add(self._spread_line, float(spread), float("nan"))
            chart.Draw(data)
        mean = deviation = None
        if len(self._spreads) == self.Length:
            mean = sum(self._spreads, Decimal.Zero) / Decimal(self.Length)
            variance = sum(((value - mean) * (value - mean) for value in self._spreads), Decimal.Zero) / Decimal(self.Length)
            deviation = Convert.ToDecimal(Math.Sqrt(float(variance)))
        self._spreads.append(spread)
        if len(self._spreads) > self.Length:
            self._spreads.pop(0)
        if not self.IsFormedAndOnlineAndAllowTrading() or self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        if self.Position != 0:
            if self._bar_index - self._entry_bar >= self.MaxHoldBars:
                self._move_to(Decimal.Zero)
                return
            gain = (future - self._entry_price) * Decimal(Math.Sign(self.Position)) / self._entry_price * Decimal(100)
            reached = min(4, max(0, int(Decimal.Floor(gain / self.TakeProfitStepPercent))))
            if reached > self._stage:
                step = self.Security.VolumeStep
                if step is None:
                    step = Decimal.One
                remaining = Decimal.Floor(self._entry_volume * Decimal(4 - reached) / Decimal(4) / step) * step
                if remaining < abs(self.Position):
                    self._stage = reached
                    self._move_to(Decimal(Math.Sign(self.Position)) * remaining)
            return
        if mean is None or deviation is None or deviation <= 0:
            return
        if spread < mean - self.BandMultiplier * deviation:
            self._move_to(self.Volume)
        elif spread > mean + self.BandMultiplier * deviation:
            self._move_to(-self.Volume)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return bitcoin_cme_spot_spread_strategy()
