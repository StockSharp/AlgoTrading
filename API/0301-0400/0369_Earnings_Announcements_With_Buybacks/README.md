# Earnings Announcements With Buybacks

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile is mandatory. PublishedAt is UTC .NET O; EventDate is yyyy-MM-dd; BuybackActive is 0 or 1. For each event, only the latest update published by the candle's actual close is eligible. Offsets count Monday–Friday dates. Entries use Volume once per known event; the scheduled exit liquidates the full actual holding and pending orders block duplicates. No synthetic event cycle or price-based buyback proxy is used.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

| Parameter | Default |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Required path |

## Inputs and execution

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
