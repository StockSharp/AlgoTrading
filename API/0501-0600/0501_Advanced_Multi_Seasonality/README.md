# Advanced Multi-Seasonality Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades based on predefined seasonal periods. Up to four periods can be configured with individual entry date, holding days and direction.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
Periods := [MM-dd|holdingDays|Buy/Sell], 1..4
active := UTC_date in [period.start, period.start+holdingDays)
period := first_configured_active_period
target := active ? period.side*Volume : 0
expired_period => target=0
overlap_priority := configuration_order
calendar := UTC; year_boundary=true; leap_day=true
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

Configure Periods before starting. Periods use UTC calendar days, including year boundaries and leap days; the first configured active period has priority.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 d |
| Periods | [] |

## Source

- [C#](CS/AdvancedMultiSeasonalityStrategy.cs)
- [Python](PY/advanced_multi_seasonality_strategy.py)
