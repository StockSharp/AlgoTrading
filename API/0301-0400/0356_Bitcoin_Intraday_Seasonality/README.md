# Bitcoin Intraday Seasonality

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
hour=UTC hour immediately after the completed candle close
budget=max(Portfolio.CurrentValue,0)
target=floor(budget/C/VolumeStep)*VolumeStep if hour in HoursLong else 0

L_entry: target-position > 0 AND abs(target-position)*C >= MinTradeUsd
S_entry: none
X_L: target = 0; full liquidation bypasses MinTradeUsd
X_S: none
```

HoursLong lists UTC hours for every trading day. The decision uses the business hour immediately following the actual closed candle, without weekday or first-week filters. Orders use native lot rounding; complete liquidation is allowed even below MinTradeUsd. Portfolio.CurrentValue is the configured capital basis.

## Default parameters

| Parameter | Default |
|---|---|
| `HoursLong` | `new[] { 0, 1, 2, 3 }` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Source

[C#](CS/BitcoinIntradaySeasonalityStrategy.cs) | [Python](PY/bitcoin_intraday_seasonality_strategy.py)
