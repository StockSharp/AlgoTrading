# EMA MACD RSI Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy combining trend filter with EMA, MACD crossovers, and RSI levels.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
MACD := EMA(C,12)-EMA(C,26); signal := EMA(MACD,9)
L := EMA(FastEmaLength)>EMA(SlowEmaLength) && cross_up(MACD,signal) && RsiBuyLevel<RSI(RsiLength)<70
S := EMA(FastEmaLength)<EMA(SlowEmaLength) && cross_down(MACD,signal) && 30<RSI(RsiLength)<RsiSellLevel
opposite_signal => reverse_full_position
opposite_signal && entry_cooldown => target=0
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 5 min |
| FastEmaLength | 50 |
| SlowEmaLength | 200 |
| RsiLength | 14 |
| RsiBuyLevel | 45 |
| RsiSellLevel | 55 |
| CooldownBars | 10 |

## Source

- [C#](CS/EmaMacdRsiStrategy.cs)
- [Python](PY/ema_macd_rsi_strategy.py)
