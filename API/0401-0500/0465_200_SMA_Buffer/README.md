# 200 SMA Buffer Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The 200 SMA Buffer strategy trades based on the price's distance from a long-term Simple Moving Average. It buys when the close rises a certain percentage above the SMA and exits when the price falls a defined percentage below it. The approach aims to capture long-term momentum while allowing a buffer around the moving average.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := C > SMA(SmaLength)*(1+EntryPercent/100)
S := false
X_L := C < SMA(SmaLength)*(1-ExitPercent/100)
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| SmaLength | 200 |
| EntryPercent | 5 |
| ExitPercent | 3 |
| CooldownBars | 10 |

## Source

- [C#](CS/SmaBufferStrategy.cs)
- [Python](PY/sma_buffer_strategy.py)
