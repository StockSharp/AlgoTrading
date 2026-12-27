# D-BoT Alpha Short SMA и RSI стратегия
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Короткая стратегия, которая продаёт, когда RSI пересекает заданный уровень снизу вверх, а цена находится ниже простой скользящей средней. Трейлинг-стоп обновляется по новым минимумам, позиции закрываются при достижении RSI уровня стопа или тейк-профита.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

RSI использует сглаживание Уайлдера. Ручной трейлинг проверяет завершённые close и отправляет рыночную заявку после завершения свечи. Время и цена исполнения отличаются от внутрисвечного стопа.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close < S => target -Volume
lowClose = min(actualEntryFill, subsequent finished closes)
held short: R >= StopRsi OR R <= TakeProfitRsi OR Close >= lowClose*(1+TrailPercent/100) => target 0
the trailing level follows finished closes; this is a market exit after bar completion
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `80` |
| `TakeProfitRsi` | `30` |
| `TrailPercent` | `1` |
