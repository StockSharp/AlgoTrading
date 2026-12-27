# Стратегия Daily Breakout Daily Shadow
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует дневные пробои, анализируя две последние завершённые дневные свечи. Любая открытая позиция закрывается в начале нового дня.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

```text
CandleType must be one UTC day; only completed daily candles enter the calculation
on completion of day D (start of next UTC day), first liquidate any previous position
bodyHigh/Low = max/min(Open,Close) of day D-1
day D Open < bodyHigh and day D Close > bodyHigh => open +Volume
day D Open > bodyLow and day D Close < bodyLow => open -Volume
otherwise remain flat
a new entry waits for the full exit fill; even a same-side daily signal closes then reopens
the final position awaits the next daily boundary, not an artificial test-end close
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Days` |
