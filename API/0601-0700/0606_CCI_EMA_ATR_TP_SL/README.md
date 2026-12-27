# CCI + EMA Strategy with Percentage or ATR TP/SL

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy combines the Commodity Channel Index (CCI) with an optional EMA trend filter and RSI confirmation.
Positions are opened when CCI exits extreme zones and optional filters allow trading.
Take profit and stop loss can be calculated either as percentages of the entry price or using ATR-based levels with a risk-reward ratio.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
TP = (high + low + close) / 3
CCI = (TP - SMA(TP, CciLength)) / (0.015 * mean_absolute_deviation(TP, CciLength))
EMA = EMA(close, EmaLength); Wilder_RSI = Wilder_RSI(close, RsiLength)
signal_Wilder_ATR = Wilder_ATR(AtrLength)
long = cross_up(CCI, Oversold) && (!IsEmaFilterEnabled || close > EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI < RsiOversold)
short = cross_down(CCI, Overbought) && (!IsEmaFilterEnabled || close < EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI > RsiOverbought)
flat && (long || short) -> target = side * Volume
distance = signal_Wilder_ATR * AtrMultiplier if IsAtrRisk else actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
held -> exit_on_subsequent_high_low_stop_or_profit
held_long && cross_up(CCI, Overbought) -> target = 0
held_short && cross_down(CCI, Oversold) -> target = 0
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Protective levels use actual entry fills. High/low tests use subsequent completed candles and submit a full market close after the candle, with stop priority when both levels are reached.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CciLength` | `20` |
| `Oversold` | `-100` |
| `Overbought` | `100` |
| `IsEmaFilterEnabled` | `true` |
| `EmaLength` | `200` |
| `IsRsiFilterEnabled` | `false` |
| `RsiLength` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `IsAtrRisk` | `true` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `CandleType` | `00:01:00` |
