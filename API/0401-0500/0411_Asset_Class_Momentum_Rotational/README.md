# Asset Class Momentum Rotational

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Allocate equal shares of Capital to the selected leaders and set every other holding to zero. Only long positions are allowed; the ranking and scheduled decision replace the prior holdings. No separate stop or take profit is configured.

Monthly; the first synchronized eligible finished candle.

```text
score = C_d / C_d[-RocLength] - 1; eligible: score > 0 AND C_d > SMA(C_d, SmaPeriod)
selected = top(TopN, eligible); empty_selection => cash
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `RocLength` | `14` |
| `SmaPeriod` | `30` |
| `CandleType` | `15 min` |
| `Universe` | `[]` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/AssetClassMomentumRotationalStrategy.cs) · [Python](PY/asset_class_momentum_rotational_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
