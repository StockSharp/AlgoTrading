# BB + RSI Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy buys when the price closes below the lower Bollinger Band while the RSI is below the buy level. The position is closed when the RSI rises above the exit level or when the price drops from the peak by the specified trailing step percentage.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := C<BB.lower && RSI<RsiBuyLevel
S := false
X_L := RSI>RsiExitLevel || C<=peak_close*(1-TrailingStep/100)
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 5 min |
| BbPeriod | 20 |
| BbDeviation | 1.5 |
| RsiPeriod | 13 |
| RsiBuyLevel | 48 |
| RsiExitLevel | 52 |
| TrailingStep | 2 |

## Source

- [C#](CS/BbRsiStrategy.cs)
- [Python](PY/bb_rsi_strategy.py)
