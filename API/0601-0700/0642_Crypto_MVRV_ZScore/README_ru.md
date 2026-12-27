# Стратегия Crypto MVRV ZScore
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия использует концепцию MVRV Z-Score для выявления экстремальных отклонений между рыночной и реализованной стоимостью.
Позиции открываются при пересечении спредового z-score заданных уровней и закрываются при обратном пересечении.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Внешние наблюдения нужно передать явно. Проверки механики на BTC/TON не подтверждают экономический смысл или доходность этих рядов. Пропуски и будущие публикации нельзя заменять ценой торгуемого инструмента.

```text
RealizedValueSecurity must explicitly identify a distinct external realized-value series
both input closes must share the same finished UTC candle timestamp; missing pairs are discarded
spread = market.Close - realizedValue.Close
window = last ZScoreCalculationPeriod synchronized spreads
z = (spread - mean(window)) / populationStandardDeviation(window)
zero deviation clears previous z and produces no signal
previousZ <= LongEntryThreshold and z > LongEntryThreshold => long signal
previousZ >= ShortEntryThreshold and z < ShortEntryThreshold => short signal
TradeDirection=null: target +Volume/-Volume; Buy/Sell permits that entry direction
an opposite forbidden-entry signal still closes an existing position
default 252 daily pairs require an external dataset with sufficient history
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Days` |
| `ZScoreCalculationPeriod` | `252` |
| `LongEntryThreshold` | `0.382` |
| `ShortEntryThreshold` | `-0.382` |
| `TradeDirection` | `null` |
| `RealizedValueSecurity` | `null` |
