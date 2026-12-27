# Z-Score Buy Sell Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy uses Z-score to detect extreme deviations from the moving average.
A position is opened when the z-score crosses above or below a threshold and a cooldown prevents repeated signals.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
z := (C-SMA(C,RollingWindow))/population_std(C,RollingWindow)
L := z<-ZThreshold && elapsed_bars_since_long>=CoolDown
S := z>ZThreshold && elapsed_bars_since_short>=CoolDown
population_std=0 => no_signal
opposite_eligible_signal => reverse_full_position
cooldown_clocks := separate_long_and_short
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 min |
| RollingWindow | 80 |
| ZThreshold | 2.8 |
| CoolDown | 5 |

## Source

- [C#](CS/ZScoreBuySellStrategy.cs)
- [Python](PY/z_score_buy_sell_strategy.py)
