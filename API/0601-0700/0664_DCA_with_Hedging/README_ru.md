# Стратегия DCA с хеджированием
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия открывает длинную позицию после трёх свечей выше EMA и короткую после трёх свечей ниже неё. Дополнительные позиции добавляются при движении цены против последнего входа на заданный процент. Вся позиция закрывается, когда цена достигает указанного процента тейк-профита от средней цены входа.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

```text
E = EMA(Close,EmaLength); count consecutive finished closes strictly above/below E
flat and at least 3 above => buy InitialPositionSize
flat and at least 3 below => sell InitialPositionSize
held long and Close <= latestActualEntryFill*(1-DcaIntervalPercent/100) => add InitialPositionSize
held short and Close >= latestActualEntryFill*(1+DcaIntervalPercent/100) => add a short InitialPositionSize
long Close >= weightedActualEntry*(1+TakeProfitPercent/100) => full close
short Close <= weightedActualEntry*(1-TakeProfitPercent/100) => full close
profit exit has priority over additions
this strategy uses one net position, in either direction; it does not open simultaneous independent hedged books
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `EmaLength` | `50` |
| `DcaIntervalPercent` | `2` |
| `TakeProfitPercent` | `2` |
| `InitialPositionSize` | `1` |

