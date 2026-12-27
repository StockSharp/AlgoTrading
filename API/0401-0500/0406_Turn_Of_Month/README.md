# Turn Of Month

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
L: remaining_weekdays_in_month <= DaysPrior OR weekday_number_in_month <= DaysAfter
X_L: outside_window; CooldownBars blocks fresh entries only
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

UTC dates use a Monday–Friday calendar without an exchange-holiday feed. Decisions execute on the first available finished candle in the scheduled interval; a daily candle cannot execute retroactively at its open. Hold the entry quantity within the interval and close the whole actual position outside it. Entry sizing uses Capital and native lot steps; there is no separate stop or take profit.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `DaysPrior` | `2` |
| `DaysAfter` | `4` |
| `CooldownBars` | `10` |
| `CandleType` | `30 min` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/TurnOfMonthStrategy.cs) · [Python](PY/turn_of_month_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
