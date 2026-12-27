# Time Series Momentum

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Monthly; the first synchronized eligible finished candle.

```text
signal = sign(C_d / C_d[-MomentumPeriod] - 1)
sigma = SD_population(last VolPeriod daily returns) * sqrt(252)
scale = min(MaxLeverage, TargetVolatility / sigma); sigma == 0 => scale = 0
target_i = signal_i * floor((Capital / count(Universe)) * scale_i / current_price_i / VolumeStep_i) * VolumeStep_i
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `MomentumPeriod` | `20` |
| `VolPeriod` | `14` |
| `CandleType` | `30 min` |
| `Universe` | `[]` |
| `TargetVolatility` | `0.1` |
| `MaxLeverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/TimeSeriesMomentumStrategy.cs) · [Python](PY/time_series_momentum_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
