# Short-Term Reversal Futures

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Buy the K highest scores and short the K lowest, with Capital/(2K) per leg. The groups are disjoint; if all scores tie, the target is flat.

By default the portfolio holds its targets until the next rebalance. A positive `StopMultiplier` enables a separate stop for each position. The distance is the multiplier times the mean absolute change in daily closes over the last `LookbackPeriod` completed sessions. A candle closing that far against the average fill price closes only that position at market. It stays flat until the next ranking. Zero multiplier or zero distance disables the stop.

Daily; signals use only closes from earlier dates.

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n sessions before `C_d`. Each linear futures contract is worth the current price times `Security.Multiplier` (1 if missing). Divide the budget per leg by that value and round down to the volume step. The same multiplier applies to `MinTradeUsd`.

## Default parameters

| Parameter | Default |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |
| `StopMultiplier` | `0` |

## Inputs and execution

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
