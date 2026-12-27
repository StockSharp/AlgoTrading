# Bitcoin Intraday Seasonality

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
hour=UTC hour immediately after the completed candle close
budget=max(Portfolio.CurrentValue,0)
target=floor(budget/C/VolumeStep)*VolumeStep if hour in HoursLong else 0

L_entry: target-position > 0 AND abs(target-position)*C >= MinTradeUsd
S_entry: none
X_L: target = 0; full liquidation bypasses MinTradeUsd
X_S: none
```

HoursLong задаёт часы UTC для каждого торгового дня. Решение относится к часу сразу после фактического закрытия свечи; фильтров дня недели и первой недели нет. Объём округляется к шагу инструмента; полное закрытие допускается и ниже MinTradeUsd. Базой капитала служит Portfolio.CurrentValue.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `HoursLong` | `new[] { 0, 1, 2, 3 }` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Исходный код

[C#](CS/BitcoinIntradaySeasonalityStrategy.cs) | [Python](PY/bitcoin_intraday_seasonality_strategy.py)
