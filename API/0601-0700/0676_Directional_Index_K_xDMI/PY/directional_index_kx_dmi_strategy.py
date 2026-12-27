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
from StockSharp.Algo.Indicators import DiPlus, DiMinus, DecimalIndicatorValue, CandleIndicatorValue

class directional_index_kx_dmi_strategy(Strategy):
    """Directional Index K xDMI trading rules."""

    def __init__(self):
        super(directional_index_kx_dmi_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["DiLength"] = self.Param("DiLength", 14).SetDisplay("DiLength", "DiLength calculation length.", "Parameters")
        self._settings["KeyLevel"] = self.Param("KeyLevel", Decimal.Parse("10", CultureInfo.InvariantCulture)).SetDisplay("KeyLevel", "KeyLevel threshold.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._previous_difference = None
        self._indicators = {}

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def DiLength(self):
        return self._settings["DiLength"].Value

    @DiLength.setter
    def DiLength(self, value):
        self._settings["DiLength"].Value = value

    @property
    def KeyLevel(self):
        return self._settings["KeyLevel"].Value

    @KeyLevel.setter
    def KeyLevel(self, value):
        self._settings["KeyLevel"].Value = value

    def _remember_order(self, order):
        self._pending = order

    def GetWorkingSecurities(self):
        return [ValueTuple[Security, DataType](self.Security, self.CandleType)]

    def OnReseted(self):
        super(directional_index_kx_dmi_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._previous_difference = None
        self._indicators = {}

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.DiLength < 1 or not 0 < self.KeyLevel < 100:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")

        super(directional_index_kx_dmi_strategy, self).OnStarted2(time)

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
        plus = self._di(True, self.DiLength, candle); minus = self._di(False, self.DiLength, candle)
        if plus is None or minus is None: return
        difference = plus - minus; before = self._previous_difference; self._previous_difference = difference
        if not self._can_trade() or before is None: return
        if self.Position != 0 and Math.Abs(difference) < self.KeyLevel: self._move_to(Decimal(0))
        elif before <= self.KeyLevel and difference > self.KeyLevel and self.Position <= 0: self._move_to(self.Volume)
        elif before >= -self.KeyLevel and difference < -self.KeyLevel and self.Position >= 0: self._move_to(-self.Volume)

    def _can_trade(self):
        return self.IsFormedAndOnlineAndAllowTrading() and (self._pending is None or self._pending.State in (OrderStates.Done, OrderStates.Failed))

    def _move_to(self, target):
        change = target - self.Position
        if change > 0:
            self.BuyMarket(change)
        elif change < 0:
            self.SellMarket(-change)

    def _di(self, plus, length, candle):
        return self._read_candle(self._indicator("di+" if plus else "di-", DiPlus if plus else DiMinus, length), candle)

    def _indicator(self, key, kind, length):
        if key not in self._indicators:
            indicator = kind()
            if length is not None: indicator.Length = length
            self._indicators[key] = indicator
        return self._indicators[key]

    def _read_candle(self, indicator, candle):
        value = indicator.Process(CandleIndicatorValue(indicator, candle))
        return value.GetValue[Decimal](None) if indicator.IsFormed and not value.IsEmpty else None

    def CreateClone(self):
        return directional_index_kx_dmi_strategy()
