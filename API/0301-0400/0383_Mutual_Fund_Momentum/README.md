# Mutual Fund Momentum Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Allocate equal shares of Capital to the selected leaders and set every other holding to zero. Only long positions are allowed; the ranking and scheduled decision replace the prior holdings. No separate stop or take profit is configured.

Quarterly; the first eligible decision in each January–March, April–June, July–September or October–December period.

```text
score = C_d / C_d[-MomentumPeriod] - 1; selected = top(1, score)
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `MomentumPeriod` | `32` |
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/MutualFundMomentumStrategy.cs) · [Python](PY/mutual_fund_momentum_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
