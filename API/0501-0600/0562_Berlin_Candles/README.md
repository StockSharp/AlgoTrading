# Berlin Candles Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy using custom Berlin candles derived from smoothed Heikin Ashi values. A long position is opened when a bullish Berlin candle closes above the Donchian baseline. A short position is opened when a bearish Berlin candle closes below the baseline.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
HA_C := (O+H+L+C)/4
HA_O := (previous_HA_O+previous_HA_C)/2
body := EMA(HA_C,Smoothing)-EMA(HA_O,Smoothing)
baseline := (highest(H,BaselinePeriod)+lowest(L,BaselinePeriod))/2
L := body>0 && smoothed_HA_C>baseline
S := body<0 && smoothed_HA_C<baseline
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| Smoothing | 1 |
| BaselinePeriod | 26 |
| CandleType | 5 min |

## Source

- [C#](CS/BerlinCandlesStrategy.cs)
- [Python](PY/berlin_candles_strategy.py)
