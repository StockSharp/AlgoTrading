import clr
clr.AddReference("StockSharp.Charting.Interfaces")
import StockSharp.Charting
clr.ImportExtensions(StockSharp.Charting)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, Nullable, TimeSpan, Decimal, Convert, Math
from StockSharp.Messages import DataType, CandleStates, OptionTypes, Sides, OrderStates
from StockSharp.Algo.Derivatives import DerivativesHelper
from StockSharp.Algo.Strategies import Strategy


class black_scholes_delta_hedge_strategy(Strategy):
    """Interval delta hedge of a declared option position using the underlying asset."""

    def __init__(self):
        super(black_scholes_delta_hedge_strategy, self).__init__()
        self._settings = {}
        self._settings["StrikePrice"] = self.Param("StrikePrice", Decimal(100)).SetDisplay("StrikePrice", "Positive European option strike.", "Parameters")
        self._settings["Volatility"] = self.Param("Volatility", Decimal.Parse("0.2")).SetDisplay("Volatility", "Annual volatility as a fraction.", "Parameters")
        self._settings["DaysToExpiry"] = self.Param("DaysToExpiry", 30).SetDisplay("DaysToExpiry", "Fallback calendar days from the first historical candle to expiry.", "Parameters")
        self._settings["ExpiryTime"] = self.Param[Nullable[DateTime]]("ExpiryTime", Nullable[DateTime]()).SetDisplay("ExpiryTime", "Explicit UTC option expiry", "Parameters")
        self._settings["OptionType"] = self.Param("OptionType", OptionTypes.Call).SetDisplay("OptionType", "European call or put payoff.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished underlying candle interval.", "Parameters")
        self._settings["PositionSide"] = self.Param("PositionSide", Sides.Buy).SetDisplay("PositionSide", "Side of the externally held option position.", "Parameters")
        self._settings["PositionSize"] = self.Param("PositionSize", Decimal.One).SetDisplay("PositionSize", "Positive number of option units to hedge.", "Parameters")
        self._settings["HedgeInterval"] = self.Param("HedgeInterval", TimeSpan.FromHours(1)).SetDisplay("HedgeInterval", "Minimum interval between underlying rebalances.", "Parameters")
        self._pending = None
        self._next_hedge = DateTime.MinValue
        self.OrderRegistering += self._remember_order
        self.RiskFreeRate = Decimal.Parse("0.05")
        self._expiry = None
        self._last_time = DateTime.MinValue
        self._delta_line = None
        self.LastOptionPrice = None


    @property
    def StrikePrice(self):
        return self._settings["StrikePrice"].Value

    @StrikePrice.setter
    def StrikePrice(self, value):
        self._settings["StrikePrice"].Value = value

    @property
    def Volatility(self):
        return self._settings["Volatility"].Value

    @Volatility.setter
    def Volatility(self, value):
        self._settings["Volatility"].Value = value

    @property
    def DaysToExpiry(self):
        return self._settings["DaysToExpiry"].Value

    @DaysToExpiry.setter
    def DaysToExpiry(self, value):
        self._settings["DaysToExpiry"].Value = value

    @property
    def OptionType(self):
        return self._settings["OptionType"].Value

    @OptionType.setter
    def OptionType(self, value):
        self._settings["OptionType"].Value = value

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def PositionSide(self):
        return self._settings["PositionSide"].Value

    @PositionSide.setter
    def PositionSide(self, value):
        self._settings["PositionSide"].Value = value

    @property
    def PositionSize(self):
        return self._settings["PositionSize"].Value

    @PositionSize.setter
    def PositionSize(self, value):
        self._settings["PositionSize"].Value = value

    @property
    def HedgeInterval(self):
        return self._settings["HedgeInterval"].Value

    @HedgeInterval.setter
    def HedgeInterval(self, value):
        self._settings["HedgeInterval"].Value = value

    @property
    def ExpiryTime(self):
        return self._settings["ExpiryTime"].Value

    @ExpiryTime.setter
    def ExpiryTime(self, value):
        self._settings["ExpiryTime"].Value = value

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(black_scholes_delta_hedge_strategy, self).OnReseted()
        self._expiry = None
        self._last_time = DateTime.MinValue
        self._delta_line = None
        self.LastOptionPrice = None
        self._pending = None
        self._next_hedge = DateTime.MinValue

    def _validate(self):
        if self.ExpiryTime is not None and self.ExpiryTime.Kind != DateTimeKind.Utc:
            raise ValueError("ExpiryTime must be expressed in UTC.")
        if self.PositionSize <= 0 or self.HedgeInterval <= TimeSpan.Zero or self.PositionSide not in (Sides.Buy, Sides.Sell) or self.StrikePrice <= 0 or self.Volatility < 0 or self.DaysToExpiry < 0 or self.OptionType not in (OptionTypes.Call, OptionTypes.Put):
            raise ValueError("Positive strike, nonnegative volatility and tenor, and a call or put are required.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise ValueError("A positive underlying candle interval is required.")

    def OnStarted2(self, time):
        self._validate()
        self._expiry = self.ExpiryTime
        super(black_scholes_delta_hedge_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._delta_line = area.Chart.CreateLineElement()
            self._delta_line.FullTitle = "Delta"
            area.Chart.AddElement(self.CreateChartArea(), self._delta_line)

    def EvaluatePrice(self, candle):
        if candle.State != CandleStates.Finished or candle.OpenTime <= self._last_time:
            return None
        self._validate()
        if self._expiry is None:
            self._expiry = self.ExpiryTime if self.ExpiryTime is not None else candle.OpenTime.AddDays(self.DaysToExpiry)
        remaining = self._expiry - candle.OpenTime.Add(self.CandleType.Arg)
        if remaining < TimeSpan.Zero:
            remaining = TimeSpan.Zero
        value = self.CalculatePrice(candle.ClosePrice, remaining)
        self._last_time = candle.OpenTime
        self.LastOptionPrice = value
        return value

    def CalculatePrice(self, spot, remaining):
        self._validate()
        spot = Convert.ToDecimal(spot)
        if spot <= 0 or remaining < TimeSpan.Zero:
            raise ValueError("Spot must be positive and remaining tenor nonnegative.")
        years = remaining.TotalDays / 365.0
        d1 = DerivativesHelper.D1(spot, self.StrikePrice, self.RiskFreeRate, Decimal.Zero, self.Volatility, years)
        return DerivativesHelper.Premium(self.OptionType, self.StrikePrice, spot, self.RiskFreeRate, Decimal.Zero, self.Volatility, years, d1)

    def _remember_order(self, order):
        self._pending = order

    def CalculateDelta(self, spot, remaining):
        self._validate()
        spot = Convert.ToDecimal(spot)
        if spot <= 0 or remaining < TimeSpan.Zero:
            raise ValueError("Spot must be positive and remaining tenor nonnegative.")
        years = remaining.TotalDays / 365.0
        if self.Volatility == 0 or remaining == TimeSpan.Zero:
            boundary = self.StrikePrice * Convert.ToDecimal(Math.Exp(-float(self.RiskFreeRate) * years))
            call_delta = Decimal.One if spot > boundary else Decimal.Zero if spot < boundary else Decimal.Parse("0.5")
            return call_delta - (Decimal.One if self.OptionType == OptionTypes.Put else Decimal.Zero)
        d1 = DerivativesHelper.D1(spot, self.StrikePrice, self.RiskFreeRate, Decimal.Zero, self.Volatility, years)
        return DerivativesHelper.Delta(self.OptionType, spot, d1)

    def _process(self, candle):
        if self.EvaluatePrice(candle) is None or not self.IsFormedAndOnlineAndAllowTrading():
            return
        if self._pending is not None and self._pending.State not in (OrderStates.Done, OrderStates.Failed):
            return
        now = candle.OpenTime.Add(self.CandleType.Arg)
        if now >= self._expiry:
            self._move_to(Decimal.Zero)
            return
        if now < self._next_hedge:
            return
        delta = self.CalculateDelta(candle.ClosePrice, self._expiry - now)
        if self._delta_line is not None:
            chart = self.GetChart()
            data = chart.CreateData()
            data.Group(candle.OpenTime).Add(self._delta_line, float(delta), float("nan"))
            chart.Draw(data)
        target = -delta * self.PositionSize * (Decimal.One if self.PositionSide == Sides.Buy else -Decimal.One)
        step = self.Security.VolumeStep
        if step is None:
            step = Decimal.One
        if step <= 0:
            raise ValueError("A positive underlying volume step is required.")
        self._move_to(Decimal.Truncate(target / step) * step)
        self._next_hedge = now.Add(self.HedgeInterval)

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def CreateClone(self):
        return black_scholes_delta_hedge_strategy()
