# Country Value Factor

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe содержит идентификаторы торгуемых инструментов страновых рынков; нужны их реальные цены в USD. CapeHistoryFile имеет заголовок PublishedAt,SecurityId,Cape: время UTC в формате .NET O, положительный CAPE, уникальная пара инструмент/публикация. CAPE поступает из внешних страновых данных, а не из вымышленных прибылей по свечам. При ребалансировке используется последняя публикация не позже OpenTime свечи и сохраняется до следующей допустимой публикации. При нехватке доступных стран распределение откладывается.

Цели фиксируются раз в месяц UTC после завершения свечей всех разных инструментов с одинаковым временем. Учитываются шаг и минимальный объём инструмента. Полное закрытие обходит MinTradeUsd, меньшие прочие корректировки пропускаются. Все ожидающие заявки учитываются до отправки; сначала идут сокращения, затем покупки, а последующие исполнения доводят остаток до цели. Портфель содержит только длинные позиции; отдельного стоп-лосса и тейк-профита нет.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Исходный код

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
