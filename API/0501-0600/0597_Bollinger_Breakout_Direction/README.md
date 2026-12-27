# Bollinger Breakout Direction

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades Bollinger Band breakouts filtered by RSI. Direction can be long, short, or both. Uses fixed stop loss and take profit based on risk/reward ratio.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
bands = SMA(close, BollingerLength) +/- BollingerMultiplier * population_STD(close, BollingerLength)
rsi = Wilder_RSI(close, RsiLength)
flat && close > upper && rsi > RsiMidline && allowed(Buy) -> target = +Volume
flat && close < lower && rsi < RsiMidline && allowed(Sell) -> target = -Volume
distance = actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
long_exit = next_low <= stop || next_high >= profit
short_exit = next_high >= stop || next_low <= profit
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Protective levels use actual entry fills. High/low tests use subsequent completed candles and submit a full market close after the candle, with stop priority when both levels are reached.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `RsiMidline` | `50` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `TradeDirection` | `null` |
| `CandleType` | `00:01:00` |
