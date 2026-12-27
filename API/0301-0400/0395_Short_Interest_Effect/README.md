# Short Interest Effect

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Buy the K highest scores and short the K lowest, with Capital/(2K) per leg. The groups are disjoint; if all scores tie, the target is flat. Hold targets until the next scheduled decision; no hidden stop or take profit is added.

Monthly; the first synchronized eligible finished candle.

```text
days_to_cover = SharesShort / AverageDailyVolume
score = -days_to_cover; L = top(K, score); S = bottom(K, score)
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `FactorHistoryFile` | `null` — Required path |
| `MaxAge` | `120 d` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

`FactorHistoryFile`

Supply the CSV header below with UTC timestamps in .NET O format, positive numeric factors and unique publication/security pairs. SharesShort may be zero. A decision reads the latest publication no later than the actual synchronized candle close and no older than MaxAge. Missing eligible inputs defer new allocation and flatten old targets at the rebalance. Files are validated; no factor is inferred from OHLC.

```csv
PublishedAt,SecurityId,SharesShort,AverageDailyVolume
```

[C#](CS/ShortInterestEffectStrategy.cs) · [Python](PY/short_interest_effect_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
