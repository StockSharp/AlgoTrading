# Волатильность криптовалют и корреляция с Bitcoin
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия открывает длинную позицию, когда индекс VIXFix и индекс волатильности BVOL7D растут, а цена выше EMA. Выход из позиции происходит при пересечении ценой EMA сверху вниз.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Внешние наблюдения нужно передать явно. Проверки механики на BTC/TON не подтверждают экономический смысл или доходность этих рядов. Пропуски и будущие публикации нельзя заменять ценой торгуемого инструмента.

```text
VolatilitySecurity must explicitly supply BVOL7D (or the declared external volatility series)
both securities must have finished candles at exactly the same UTC timestamp
VIXFix = 100*(highest(market.Close,VixFixLength)-market.Low)/highest(market.Close,VixFixLength)
E = EMA(market.Close,EmaLength), seeded by SMA
flat and VIXFix > previousVIXFix and external.Close > previousExternalClose and market.Close > E => target +Volume
held long and market.Close < E => target 0
no short entry; no implicit price substitute for the external index
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `VixFixLength` | `22` |
| `EmaLength` | `50` |
| `VolatilitySecurity` | `null` |
