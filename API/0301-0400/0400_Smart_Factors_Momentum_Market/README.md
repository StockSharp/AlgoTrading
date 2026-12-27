# Smart Factors Momentum Market

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Allocate equal shares of Capital to the selected leaders and set every other holding to zero. Only long positions are allowed; the ranking and scheduled decision replace the prior holdings. No separate stop or take profit is configured.

Daily; signals use only closes from earlier dates.

```text
market_momentum = C_d(Security) / C_d(Security)[-SlowPeriod] - 1
factor_momentum = mean(C_d(factor) / C_d(factor)[-FastPeriod] - 1 for factor in FactorUniverse)
L(Security): market_momentum > 0 AND factor_momentum > 0; X_L otherwise
Security target = floor(Capital / current_price / VolumeStep) * VolumeStep; FactorUniverse targets = 0
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `FastPeriod` | `8` |
| `SlowPeriod` | `24` |
| `CandleType` | `5 min` |
| `FactorUniverse` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/SmartFactorsMomentumMarketStrategy.cs) · [Python](PY/smart_factors_momentum_market_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
