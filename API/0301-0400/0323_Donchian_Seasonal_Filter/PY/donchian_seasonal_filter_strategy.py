import clr
clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTimeKind, DateTime, Decimal, InvalidOperationException, Math, TimeSpan, ValueTuple
from System.Globalization import CultureInfo, DateTimeStyles, NumberStyles
from System.IO import File
from StockSharp.Algo.Indicators import *
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription
from StockSharp.Messages import CandleStates, DataType, Level1Fields, MessageTypes, OrderStates, Unit, UnitTypes
from indicator_extensions import process_candle, process_float, to_decimal


class donchian_seasonal_filter_strategy(Strategy):
    def __init__(self):
        super(donchian_seasonal_filter_strategy, self).__init__()
        self._pDonchianPeriod = self.Param("DonchianPeriod", 20).SetDisplay("Donchian Period", "Donchian Period", "Strategy")
        self._pSeasonalThreshold = self.Param("SeasonalThreshold", 0.5).SetDisplay("Seasonal Threshold", "Seasonal Threshold", "Strategy")
        self._pSeasonalDataCount = self.Param("SeasonalDataCount", 5).SetDisplay("Seasonal Data Count", "Seasonal Data Count", "Strategy")
        self._pSignalCooldownBars = self.Param("SignalCooldownBars", 12).SetDisplay("Signal Cooldown Bars", "Signal Cooldown Bars", "Strategy")
        self._pCandleType = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(15))).SetDisplay("Candle Type", "Candle Type", "Strategy")
        self._pSeasonalityHistoryFile = self.Param("SeasonalityHistoryFile", None).SetDisplay("Seasonality History File", "Seasonality History File", "Strategy")
        self._pMinimumSeasonalSamples = self.Param("MinimumSeasonalSamples", 2).SetDisplay("Minimum Seasonal Samples", "Minimum Seasonal Samples", "Strategy")
        self.OrderRegistering += self._record_pending
        self._reset_state()

    @property
    def DonchianPeriod(self):
        return int(self._pDonchianPeriod.Value)

    @DonchianPeriod.setter
    def DonchianPeriod(self, value):
        self._pDonchianPeriod.Value = value

    @property
    def SeasonalThreshold(self):
        return float(self._pSeasonalThreshold.Value)

    @SeasonalThreshold.setter
    def SeasonalThreshold(self, value):
        self._pSeasonalThreshold.Value = value

    @property
    def SeasonalDataCount(self):
        return int(self._pSeasonalDataCount.Value)

    @SeasonalDataCount.setter
    def SeasonalDataCount(self, value):
        self._pSeasonalDataCount.Value = value

    @property
    def SignalCooldownBars(self):
        return int(self._pSignalCooldownBars.Value)

    @SignalCooldownBars.setter
    def SignalCooldownBars(self, value):
        self._pSignalCooldownBars.Value = value

    @property
    def CandleType(self):
        return self._pCandleType.Value

    @CandleType.setter
    def CandleType(self, value):
        self._pCandleType.Value = value

    @property
    def SeasonalityHistoryFile(self):
        return self._pSeasonalityHistoryFile.Value

    @SeasonalityHistoryFile.setter
    def SeasonalityHistoryFile(self, value):
        self._pSeasonalityHistoryFile.Value = value

    @property
    def MinimumSeasonalSamples(self):
        return int(self._pMinimumSeasonalSamples.Value)

    @MinimumSeasonalSamples.setter
    def MinimumSeasonalSamples(self, value):
        self._pMinimumSeasonalSamples.Value = value

    def GetWorkingSecurities(self):
        if self.Security is None:
            return []
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def _reset_state(self):
        self._last_time = DateTime.MinValue
        self._pending_order = None
        self._cooldown = 0
        self._previous_high = self._previous_low = None
        self._seasons = []

    def OnReseted(self):
        super(donchian_seasonal_filter_strategy, self).OnReseted()
        self._reset_state()

    def OnStarted2(self, time):
        if self.Security is None:
            raise InvalidOperationException("A security is required.")
        super(donchian_seasonal_filter_strategy, self).OnStarted2(time)
        self._reset_state()
        self._load_seasons()
        self._high,self._low = Highest(),Lowest()
        self._high.Length = self.DonchianPeriod
        self._low.Length = self.DonchianPeriod
        subscription = self.SubscribeCandles(self.CandleType)
        subscription.Bind(self._process_candle).Start()
        self.StartProtection(Unit(Decimal(2), UnitTypes.Percent), Unit(Decimal(2.0), UnitTypes.Percent), useMarketOrders=True, isLocalStop=True)
        for field in (Level1Fields.BestBidPrice, Level1Fields.BestAskPrice):
            quotes = Subscription(DataType.Level1, self.Security)
            quotes.MarketData.BuildField = field
            self.SubscribeLevel1(quotes).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, subscription)
            self.DrawOwnTrades(area)
            self._plot(area, self._high)
            self._plot(area, self._low)

    def _plot(self, area, indicator):
        element = self.DrawIndicator(area, indicator)

        def draw(_, value):
            data = area.Chart.CreateData()
            data.Group(value.Time).Add(element, value)
            area.Chart.Draw(data)

        indicator.Changed += draw

    def _record_pending(self, order):
        self._pending_order = order

    @property
    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending_order is None or self._pending_order.State in (OrderStates.Done, OrderStates.Failed))

    def _apply_target(self, target):
        if not isinstance(target, Decimal):
            target = Decimal(target)
        delta = Decimal.Subtract(target, self.Position)
        if delta > 0:
            self._pending_order = self.BuyMarket(delta)
        elif delta < 0:
            self._pending_order = self.SellMarket(Decimal.Negate(delta))

    def _candle_value(self, indicator, candle):
        value = process_candle(indicator, candle)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _number_value(self, indicator, number, time):
        value = process_float(indicator, number, time, True)
        return 0.0 if value.IsEmpty else float(to_decimal(value))

    def _process_candle(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return
        self._last_time = candle.OpenTime
        high = self._number_value(self._high,float(candle.HighPrice),candle.OpenTime)
        low = self._number_value(self._low,float(candle.LowPrice),candle.OpenTime)
        upper,lower = self._previous_high,self._previous_low
        if self._high.IsFormed and self._low.IsFormed:
            self._previous_high,self._previous_low = high,low
        if upper is None or lower is None:
            return
        time = candle.OpenTime
        history = [change for month,change in self._seasons if month.Month == time.Month and time.Year-self.SeasonalDataCount <= month.Year < time.Year]
        enough = len(history) >= self.MinimumSeasonalSamples
        strength = sum(history)/len(history) if enough else 0.0
        price = float(candle.ClosePrice)
        self._trade_signals(enough and strength > self.SeasonalThreshold and price > upper,
            enough and strength < -self.SeasonalThreshold and price < lower,price < (upper+lower)/2.0,price > (upper+lower)/2.0)

    def _trade_signals(self,buy,sell,close_long,close_short):
        cooling = self._cooldown > 0
        if cooling:
            self._cooldown -= 1
        if not self._can_trade:
            return
        side = 1 if buy else -1 if sell else 0
        position = float(self.Position)
        if position != 0:
            if close_long if position > 0 else close_short:
                self._apply_target(0)
                self._cooldown = self.SignalCooldownBars
        elif not cooling and side != 0:
            self._apply_target(self.Volume if side > 0 else Decimal.Negate(self.Volume))
            self._cooldown = self.SignalCooldownBars

    def _load_seasons(self):
        if not self.SeasonalityHistoryFile or not File.Exists(self.SeasonalityHistoryFile) or self.MinimumSeasonalSamples < 1:
            raise InvalidOperationException("SeasonalityHistoryFile and a positive MinimumSeasonalSamples are required.")
        lines = list(File.ReadAllLines(self.SeasonalityHistoryFile))
        if len(lines) < 2 or lines[0].strip() != "SecurityId,Month,Open,Close":
            raise InvalidOperationException("SeasonalityHistoryFile requires SecurityId,Month,Open,Close.")
        keys = set()
        for line in lines[1:]:
            row = [v.strip() for v in line.split(",")]
            if len(row) != 4:
                raise InvalidOperationException("SeasonalityHistoryFile contains an invalid monthly observation.")
            try:
                month = DateTime.ParseExact(row[1],"yyyy-MM",CultureInfo.InvariantCulture)
                opening,closing = float(Decimal.Parse(row[2],NumberStyles.Float,CultureInfo.InvariantCulture)),float(Decimal.Parse(row[3],NumberStyles.Float,CultureInfo.InvariantCulture))
            except:
                raise InvalidOperationException("SeasonalityHistoryFile contains an invalid monthly observation.")
            key = (row[0].upper(),month.Ticks)
            if opening <= 0 or closing <= 0 or not row[0] or key in keys:
                raise InvalidOperationException("SeasonalityHistoryFile contains an invalid or duplicate monthly observation.")
            keys.add(key)
            if row[0].upper() == self.Security.Id.upper():
                self._seasons.append((month,(closing/opening-1.0)*100.0))

    def CreateClone(self):
        return donchian_seasonal_filter_strategy()
