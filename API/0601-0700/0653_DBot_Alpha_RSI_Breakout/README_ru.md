# Пробой RSI Alpha
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Использует SMA и RSI для входа при пересечении RSI выше уровня, когда цена выше SMA. После достижения уровня тейк-профита включается трейлинг-стоп. Выход по уровню RSI стоп-лосс, тейк-профиту или трейлинг-стопу.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

RSI использует сглаживание Уайлдера. Ручной трейлинг проверяет завершённые close и отправляет рыночную заявку после завершения свечи. Время и цена исполнения отличаются от внутрисвечного стопа.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close > S => target +Volume
highClose = max(actualEntryFill, subsequent finished closes)
R < StopRsi => target 0
R >= TakeProfitRsi: if trailing disabled, target 0; otherwise arm the trailing exit
armed trailing and Close <= highClose*(1-TrailPercent/100) => target 0
manual exits are evaluated after finished candles; no intrabar stop execution is claimed
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `40` |
| `TakeProfitRsi` | `75` |
| `TrailPercent` | `1` |
| `IsTrailingEnabled` | `true` |
