# Best Dollar Cost Average Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy accumulates a position by investing a fixed amount of capital at regular
intervals between user-defined start and end dates. Each purchase occurs at the close
of the selected timeframe regardless of price, implementing a classic dollar cost
averaging approach.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
period := Daily | ISO_Monday_Weekly | Calendar_Monthly
StartDate<=UTC_date<=EndDate && not_bought(period) => buy floor_step(AmountPerPeriod/C)
hold_accumulated_position := true
automatic_sell := false
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

The default date range is historical. Configure StartDate and EndDate for another period; purchases are calendar based and accumulated positions are held.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 5 min |
| AmountPerPeriod | 100 |
| Interval | "Weekly" |
| StartDate | new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc) |
| EndDate | new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc) |

## Source

- [C#](CS/BestDollarCostAverageStrategy.cs)
- [Python](PY/best_dollar_cost_average_strategy.py)
