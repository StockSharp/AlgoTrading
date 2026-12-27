# Term Structure Commodities

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

Rebalance monthly on synchronized finished candles. Reassess the eligible curves immediately when an existing holding's carry changes sign or enters its RollDays window; an eligible replacement curve can then receive the released allocation.

```text
Curves = ["frontId|deferredId", ...]; expiry_deferred > expiry_front
carry = log(price_front / price_deferred) * 365 / (expiry_deferred - expiry_front).TotalDays
L: K highest positive carry; S: K lowest negative carry; traded instruments = front contracts
budget_per_leg = Capital / (2 * K)
X: candle_date >= expiry_front.Date - RollDays; rollover requires another configured eligible curve
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `CandleType` | `30 min` |
| `Curves` | `[]` |
| `K` | `1` |
| `RollDays` | `5` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/TermStructureCommoditiesStrategy.cs) · [Python](PY/term_structure_commodities_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
