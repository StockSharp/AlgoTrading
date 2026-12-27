# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует только покупки по полосам Боллинджера с текущей свечой и углам настоящего SMI и гистограммы MACD. За `SmiLength` вычисляются `D = close − (максимальный high + минимальный low) / 2`, `R = максимальный high − минимальный low`. D и R дважды сглаживаются EMA за `SmiSignalLength`; SMI равен `200 × сглаженный D / сглаженный R`, при нулевом диапазоне — нулю. Гистограмма MACD — разность `EMA(MacdFast) − EMA(MacdSlow)` минус её `EMA(MacdSignal)`.

Угол каждого ряда — `atan(текущее − предыдущее) × 180 / pi`. Из нулевой позиции close не выше нижней полосы, `0 < угол SMI < SmiAngleThreshold` и `0 < угол гистограммы < MacdAngleThreshold` открывают покупку. Close не ниже верхней полосы полностью закрывает её. Нужен прогрев всех окон и предыдущие значения. Угол MACD использует исходные ценовые единицы инструмента и зависит от их масштаба. По умолчанию свечи часовые; защитного стопа нет.

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
