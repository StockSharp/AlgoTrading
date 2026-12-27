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
from StockSharp.Algo.Indicators import CommodityChannelIndex, ExponentialMovingAverage, RelativeStrengthIndex, AverageTrueRange, DecimalIndicatorValue, CandleIndicatorValue

class cci_ema_atr_tp_sl_strategy(Strategy):
    """CCI + EMA Strategy with Percentage or ATR TP/SL"""

    def __init__(self):
        super(cci_ema_atr_tp_sl_strategy, self).__init__()
        self._settings = {}
        self._settings["CciLength"] = self.Param("CciLength", 20).SetDisplay("CciLength", "Typical-price CCI window.", "Parameters")
        self._settings["Oversold"] = self.Param("Oversold", Decimal.Parse("-100", CultureInfo.InvariantCulture)).SetDisplay("Oversold", "CCI lower crossing level.", "Parameters")
        self._settings["Overbought"] = self.Param("Overbought", Decimal.Parse("100", CultureInfo.InvariantCulture)).SetDisplay("Overbought", "CCI upper crossing level.", "Parameters")
        self._settings["IsEmaFilterEnabled"] = self.Param("IsEmaFilterEnabled", True).SetDisplay("IsEmaFilterEnabled", "Require price on the entry side of EMA.", "Parameters")
        self._settings["EmaLength"] = self.Param("EmaLength", 200).SetDisplay("EmaLength", "EMA trend filter.", "Parameters")
        self._settings["IsRsiFilterEnabled"] = self.Param("IsRsiFilterEnabled", False).SetDisplay("IsRsiFilterEnabled", "Require RSI in the corresponding extreme zone.", "Parameters")
        self._settings["RsiLength"] = self.Param("RsiLength", 14).SetDisplay("RsiLength", "Wilder RSI length.", "Parameters")
        self._settings["RsiOversold"] = self.Param("RsiOversold", Decimal.Parse("30", CultureInfo.InvariantCulture)).SetDisplay("RsiOversold", "Long RSI filter threshold.", "Parameters")
        self._settings["RsiOverbought"] = self.Param("RsiOverbought", Decimal.Parse("70", CultureInfo.InvariantCulture)).SetDisplay("RsiOverbought", "Short RSI filter threshold.", "Parameters")
        self._settings["IsAtrRisk"] = self.Param("IsAtrRisk", True).SetDisplay("IsAtrRisk", "Use frozen signal ATR instead of entry-price percentage.", "Parameters")
        self._settings["AtrLength"] = self.Param("AtrLength", 14).SetDisplay("AtrLength", "Wilder ATR length.", "Parameters")
        self._settings["AtrMultiplier"] = self.Param("AtrMultiplier", Decimal.Parse("1.5", CultureInfo.InvariantCulture)).SetDisplay("AtrMultiplier", "ATR stop multiple.", "Parameters")
        self._settings["StopLossPercent"] = self.Param("StopLossPercent", Decimal.Parse("1", CultureInfo.InvariantCulture)).SetDisplay("StopLossPercent", "Percentage stop when ATR risk is disabled.", "Parameters")
        self._settings["RewardRiskRatio"] = self.Param("RewardRiskRatio", Decimal.Parse("2", CultureInfo.InvariantCulture)).SetDisplay("RewardRiskRatio", "Profit distance divided by initial stop distance.", "Parameters")
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._last_time = DateTime.MinValue
        self._pending = None
        self.OrderRegistering += self._remember_order
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self.OwnTradeReceived += self._on_fill
        self._cci = self._ema = self._rsi = self._atr = None
        self._previous_cci = None
        self._planned_distance = Decimal(0)

    @property
    def CciLength(self):
        return self._settings["CciLength"].Value

    @CciLength.setter
    def CciLength(self, value):
        self._settings["CciLength"].Value = value

    @property
    def Oversold(self):
        return self._settings["Oversold"].Value

    @Oversold.setter
    def Oversold(self, value):
        self._settings["Oversold"].Value = value

    @property
    def Overbought(self):
        return self._settings["Overbought"].Value

    @Overbought.setter
    def Overbought(self, value):
        self._settings["Overbought"].Value = value

    @property
    def IsEmaFilterEnabled(self):
        return self._settings["IsEmaFilterEnabled"].Value

    @IsEmaFilterEnabled.setter
    def IsEmaFilterEnabled(self, value):
        self._settings["IsEmaFilterEnabled"].Value = value

    @property
    def EmaLength(self):
        return self._settings["EmaLength"].Value

    @EmaLength.setter
    def EmaLength(self, value):
        self._settings["EmaLength"].Value = value

    @property
    def IsRsiFilterEnabled(self):
        return self._settings["IsRsiFilterEnabled"].Value

    @IsRsiFilterEnabled.setter
    def IsRsiFilterEnabled(self, value):
        self._settings["IsRsiFilterEnabled"].Value = value

    @property
    def RsiLength(self):
        return self._settings["RsiLength"].Value

    @RsiLength.setter
    def RsiLength(self, value):
        self._settings["RsiLength"].Value = value

    @property
    def RsiOversold(self):
        return self._settings["RsiOversold"].Value

    @RsiOversold.setter
    def RsiOversold(self, value):
        self._settings["RsiOversold"].Value = value

    @property
    def RsiOverbought(self):
        return self._settings["RsiOverbought"].Value

    @RsiOverbought.setter
    def RsiOverbought(self, value):
        self._settings["RsiOverbought"].Value = value

    @property
    def IsAtrRisk(self):
        return self._settings["IsAtrRisk"].Value

    @IsAtrRisk.setter
    def IsAtrRisk(self, value):
        self._settings["IsAtrRisk"].Value = value

    @property
    def AtrLength(self):
        return self._settings["AtrLength"].Value

    @AtrLength.setter
    def AtrLength(self, value):
        self._settings["AtrLength"].Value = value

    @property
    def AtrMultiplier(self):
        return self._settings["AtrMultiplier"].Value

    @AtrMultiplier.setter
    def AtrMultiplier(self, value):
        self._settings["AtrMultiplier"].Value = value

    @property
    def StopLossPercent(self):
        return self._settings["StopLossPercent"].Value

    @StopLossPercent.setter
    def StopLossPercent(self, value):
        self._settings["StopLossPercent"].Value = value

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
        super(cci_ema_atr_tp_sl_strategy, self).OnReseted()
        self._last_time = DateTime.MinValue
        self._pending = None
        self._entry_price = self._filled_position = self._stop_price = self._target_price = Decimal(0)
        self._cci = self._ema = self._rsi = self._atr = None
        self._previous_cci = None
        self._planned_distance = Decimal(0)

    def OnStarted2(self, time):
        if not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or self.CciLength < 2 or self.Oversold >= self.Overbought or self.EmaLength < 1 or self.RsiLength < 1 or self.RsiOversold <= 0 or self.RsiOverbought >= 100 or self.RsiOversold >= self.RsiOverbought or self.AtrLength < 1 or self.AtrMultiplier <= 0 or self.StopLossPercent <= 0 or self.RewardRiskRatio <= 0:
            raise InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.")
        self._cci = CommodityChannelIndex(); self._cci.Length = self.CciLength
        self._ema = ExponentialMovingAverage(); self._ema.Length = self.EmaLength
        self._rsi = RelativeStrengthIndex(); self._rsi.Length = self.RsiLength
        self._atr = AverageTrueRange(); self._atr.Length = self.AtrLength
        super(cci_ema_atr_tp_sl_strategy, self).OnStarted2(time)

        candles = self.SubscribeCandles(self.CandleType)
        candles.Bind(self._process).Start()
        area = self.CreateChartArea()
        if area is not None:
            self.DrawCandles(area, candles)
            self.DrawOwnTrades(area)
            self._plot(area, self._ema)
            self._plot(self.CreateChartArea(), self._cci)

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
        output = self._cci.Process(CandleIndicatorValue(self._cci, candle))
        cci = output.GetValue[Decimal](None) if self._cci.IsFormed and not output.IsEmpty else None
        prior = self._previous_cci; self._previous_cci = cci
        ema = self._read(self._ema, candle.ClosePrice, candle.OpenTime); rsi = self._read(self._rsi, candle.ClosePrice, candle.OpenTime)
        output = self._atr.Process(CandleIndicatorValue(self._atr, candle)); atr = output.GetValue[Decimal](None) if self._atr.IsFormed else None
        if not self._can_trade(): return
        if self.Position != 0:
            protected_exit = (candle.LowPrice <= self._stop_price or candle.HighPrice >= self._target_price) if self.Position > 0 else (candle.HighPrice >= self._stop_price or candle.LowPrice <= self._target_price)
            oscillator_exit = cci is not None and prior is not None and ((prior <= self.Overbought and cci > self.Overbought) if self.Position > 0 else (prior >= self.Oversold and cci < self.Oversold))
            if protected_exit or oscillator_exit: self._move_to(Decimal(0))
            return
        if cci is None or prior is None or (self.IsEmaFilterEnabled and ema is None) or (self.IsRsiFilterEnabled and rsi is None) or (self.IsAtrRisk and atr is None): return
        buy = prior <= self.Oversold and cci > self.Oversold and (not self.IsEmaFilterEnabled or candle.ClosePrice > ema) and (not self.IsRsiFilterEnabled or rsi < self.RsiOversold)
        sell = prior >= self.Overbought and cci < self.Overbought and (not self.IsEmaFilterEnabled or candle.ClosePrice < ema) and (not self.IsRsiFilterEnabled or rsi > self.RsiOverbought)
        if not buy and not sell: return
        self._planned_distance = atr * self.AtrMultiplier if self.IsAtrRisk else Decimal(0)
        self._move_to(self.Volume if buy else -self.Volume)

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
        distance = self._planned_distance if self.IsAtrRisk else self._entry_price * self.StopLossPercent / Decimal(100)
        side = Decimal(Math.Sign(self.Position))
        self._stop_price = self._entry_price - side * distance
        self._target_price = self._entry_price + side * distance * self.RewardRiskRatio

    def CreateClone(self):
        return cci_ema_atr_tp_sl_strategy()
