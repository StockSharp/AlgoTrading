import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security
from StockSharp.Algo.Indicators import SimpleMovingAverage, DecimalIndicatorValue, CandleIndicatorValue

class commitment_of_trader_r_strategy(Strategy):
    """Commitment of Trader R Strategy"""

    def __init__(self):
        super(commitment_of_trader_r_strategy, self).__init__()
        self._settings = {}
        self._settings["WilliamsPeriod"] = self.Param("WilliamsPeriod", 252).SetDisplay("WilliamsPeriod", "Rolling high-low window for Williams percent R.", "Parameters")
        self._settings["UpperThreshold"] = self.Param("UpperThreshold", Decimal.Parse("-10", CultureInfo.InvariantCulture)).SetDisplay("UpperThreshold", "Long zone boundary.", "Parameters")
        self._settings["LowerThreshold"] = self.Param("LowerThreshold", Decimal.Parse("-90", CultureInfo.InvariantCulture)).SetDisplay("LowerThreshold", "Short zone boundary.", "Parameters")
        self._settings["SmaEnabled"] = self.Param("SmaEnabled", True).SetDisplay("SmaEnabled", "Require price confirmation from SMA.", "Parameters")
        self._settings["SmaLength"] = self.Param("SmaLength", 200).SetDisplay("SmaLength", "Close SMA filter window.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromDays(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._average = None
        self._prices = []

    @property
    def WilliamsPeriod(self):
        return self._settings["WilliamsPeriod"].Value

    @WilliamsPeriod.setter
    def WilliamsPeriod(self, value):
        self._settings["WilliamsPeriod"].Value = value

    @property
    def UpperThreshold(self):
        return self._settings["UpperThreshold"].Value

    @UpperThreshold.setter
    def UpperThreshold(self, value):
        self._settings["UpperThreshold"].Value = value

    @property
    def LowerThreshold(self):
        return self._settings["LowerThreshold"].Value

    @LowerThreshold.setter
    def LowerThreshold(self, value):
        self._settings["LowerThreshold"].Value = value

    @property
    def IsSmaEnabled(self):
        return self._settings["SmaEnabled"].Value

    @IsSmaEnabled.setter
    def IsSmaEnabled(self, value):
        self._settings["SmaEnabled"].Value = value

    @property
    def SmaLength(self):
        return self._settings["SmaLength"].Value

    @SmaLength.setter
    def SmaLength(self, value):
        self._settings["SmaLength"].Value = value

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
        super(commitment_of_trader_r_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._average = None
        self._prices = []

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.WilliamsPeriod < 2 or self.SmaLength < 1 or self.LowerThreshold < -100 or self.UpperThreshold > 0 or self.LowerThreshold >= self.UpperThreshold:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._average = SimpleMovingAverage(); self._average.Length = self.SmaLength
        super(commitment_of_trader_r_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._average)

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
        average = self._read(self._average, candle.ClosePrice, candle.OpenTime)
        self._prices.append((candle.HighPrice, candle.LowPrice))
        if len(self._prices) > self.WilliamsPeriod: self._prices.pop(0)
        if not self._can_trade() or len(self._prices) != self.WilliamsPeriod or (self.IsSmaEnabled and average is None): return
        high = max(v[0] for v in self._prices); low = min(v[1] for v in self._prices)
        if high == low: return
        r = Decimal(-100) * (high - candle.ClosePrice) / (high - low)
        if (self.Position > 0 and r < self.UpperThreshold) or (self.Position < 0 and r > self.LowerThreshold):
            self._move_to(Decimal(0)); return
        if r > self.UpperThreshold and (not self.IsSmaEnabled or candle.ClosePrice > average): self._move_to(self.Volume)
        elif r < self.LowerThreshold and (not self.IsSmaEnabled or candle.ClosePrice < average): self._move_to(-self.Volume)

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

    def CreateClone(self):
        return commitment_of_trader_r_strategy()
