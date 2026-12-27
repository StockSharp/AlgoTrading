# AI Volume Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

AI Volume Strategy hunts for sudden participation bursts. A volume spike occurs when current volume exceeds its EMA by a given multiplier. If the spike aligns with the 50-period price EMA and the candle color, the strategy enters in that direction. Each trade is closed after a fixed number of bars.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
spike := V>EMA(V,VolumeEmaLength)*VolumeMultiplier
L := position=0 && spike && C>EMA(PriceEmaLength) && C>O
S := position=0 && spike && C<EMA(PriceEmaLength) && C<O
observed_holding_bars>=ExitBars => target=0
opposite_entry_signal_during_holding => hold
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 min |
| PriceEmaLength | 50 |
| VolumeEmaLength | 20 |
| VolumeMultiplier | 2 |
| ExitBars | 5 |
| CooldownBars | 15 |

## Source

- [C#](CS/AiVolumeStrategy.cs)
- [Python](PY/ai_volume_strategy.py)
