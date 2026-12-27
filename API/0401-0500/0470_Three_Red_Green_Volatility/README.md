# Three Red / Three Green Strategy with ATR Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Enters long after three consecutive bearish candles if ATR is above its 30-period SMA. Exits after three bullish candles or when maximum trade duration is reached.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := consecutive_red_candles>=3 && (AtrPeriod=0 || ATR(AtrPeriod)>SMA(ATR,30))
S := false
X_L := observed_holding_bars>=MaxTradeDuration || (IsGreenExitEnabled && consecutive_green_candles>=3)
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| MaxTradeDuration | 20 |
| AtrPeriod | 14 |
| CooldownBars | 12 |
| IsGreenExitEnabled | true |

## Source

- [C#](CS/ThreeRedGreenVolatilityStrategy.cs)
- [Python](PY/three_red_green_volatility_strategy.py)
