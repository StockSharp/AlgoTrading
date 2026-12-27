import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, Nullable, TimeSpan, Decimal, Convert
from StockSharp.Messages import DataType, CandleStates, OptionTypes, Sides, OrderStates
from StockSharp.Algo.Derivatives import DerivativesHelper
from StockSharp.Algo.Strategies import Strategy


class black_scholes_option_pricing_strategy(Strategy):
    """European Black-Scholes calculator driven by finished underlying candles."""

    def __init__(self):
        super(black_scholes_option_pricing_strategy, self).__init__()
        self._settings = {}
        self._settings["StrikePrice"] = self.Param("StrikePrice", Decimal(100)).SetDisplay("StrikePrice", "Positive European option strike.", "Parameters")
        self._settings["Volatility"] = self.Param("Volatility", Decimal.Parse("0.2")).SetDisplay("Volatility", "Annual volatility as a fraction.", "Parameters")
        self._settings["DaysToExpiry"] = self.Param("DaysToExpiry", 30).SetDisplay("DaysToExpiry", "Fallback calendar days from the first historical candle to expiry.", "Parameters")
        self._settings["ExpiryTime"] = self.Param[Nullable[DateTime]]("ExpiryTime", Nullable[DateTime]()).SetDisplay("ExpiryTime", "Explicit UTC option expiry", "Parameters")
        self._settings["OptionType"] = self.Param("OptionType", OptionTypes.Call).SetDisplay("OptionType", "European call or put payoff.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished underlying candle interval.", "Parameters")
        self.RiskFreeRate = Decimal.Parse("0.05")
        self._expiry = None
        self._last_time = DateTime.MinValue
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
    def ExpiryTime(self):
        return self._settings["ExpiryTime"].Value

    @ExpiryTime.setter
    def ExpiryTime(self, value):
        self._settings["ExpiryTime"].Value = value

    def GetWorkingSecurities(self):
        return [(self.Security, self.CandleType)]

    def OnReseted(self):
        super(black_scholes_option_pricing_strategy, self).OnReseted()
        self._expiry = None
        self._last_time = DateTime.MinValue
        self.LastOptionPrice = None

    def _validate(self):
        if self.ExpiryTime is not None and self.ExpiryTime.Kind != DateTimeKind.Utc:
            raise ValueError("ExpiryTime must be expressed in UTC.")
        if self.StrikePrice <= 0 or self.Volatility < 0 or self.DaysToExpiry < 0 or self.OptionType not in (OptionTypes.Call, OptionTypes.Put):
            raise ValueError("Positive strike, nonnegative volatility and tenor, and a call or put are required.")
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero:
            raise ValueError("A positive underlying candle interval is required.")

    def OnStarted2(self, time):
        self._validate()
        self._expiry = self.ExpiryTime
        super(black_scholes_option_pricing_strategy, self).OnStarted2(time)
        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self.EvaluatePrice).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)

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

    def CreateClone(self):
        return black_scholes_option_pricing_strategy()
