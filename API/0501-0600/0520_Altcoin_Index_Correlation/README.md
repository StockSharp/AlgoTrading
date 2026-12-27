# Altcoin Index Correlation Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy compares EMA trends on the traded instrument and a reference index. It opens long when both fast EMAs are above their slow EMAs, and short when both are below. Optional inverse logic allows trading against the index trend or skipping the index completely.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
main := sign(main_fast_EMA-main_slow_EMA)
index := sign(index_fast_EMA-index_slow_EMA)*(IsInverseSignal ? -1 : 1)
IsIndexReferenceSkipped => index=main
L/S := main=index && main!=0
required := formed_inputs && (skip || main.OpenTime=index.OpenTime)
opposite_synchronized_signal => reverse_full_position
missing_or_stale_reference => no_signal
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

Provide IndexSecurity, or explicitly enable IsIndexReferenceSkipped. Both instruments must have formed candles with the same opening timestamp.

## Default parameters

| Parameter | Default |
|---|---|
| FastEmaLength | 47 |
| SlowEmaLength | 50 |
| IndexFastEmaLength | 47 |
| IndexSlowEmaLength | 50 |
| CandleType | 5 min |
| IsIndexReferenceSkipped | false |
| IsInverseSignal | false |
| IndexSecurity | null |

## Source

- [C#](CS/AltcoinIndexCorrelationStrategy.cs)
- [Python](PY/altcoin_index_correlation_strategy.py)
