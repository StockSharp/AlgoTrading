# Month12 Cycle Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Buy the K highest scores and short the K lowest, with (Capital × Leverage)/(2K) per leg. The groups are disjoint; if all scores tie, the target is flat. Hold targets until the next scheduled decision; no hidden stop or take profit is added.

Monthly; the first synchronized eligible finished candle.

```text
m = current_calendar_month - 12 months
score = month_close[m] / month_close[m-1] - 1
K = max(1, floor(count(Universe) / Quantiles)); gross_budget = Capital * Leverage
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `Quantiles` | `10` |
| `Leverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/Month12CycleStrategy.cs) · [Python](PY/month12_cycle_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
