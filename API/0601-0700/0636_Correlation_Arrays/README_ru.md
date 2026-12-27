# Стратегия корреляции массивов
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия рассчитывает скользящую матрицу корреляции для максимум шести инструментов. Она фиксирует уровни корреляции по настраиваемым порогам, помогая оценить взаимосвязь активов. Стратегия предназначена только для анализа и не совершает сделок.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Результаты обновляются только новыми завершёнными свечами. Незавершённые, повторные и более старые входные данные сохраняют прежнее состояние. C# и Python выполняют одинаковые расчёты; модуль не регистрирует торговых заявок.

```text
at most 6 distinct securities; default empty selection = strategy.Security
accept only new finished candles for each security
a matrix row requires all selected securities at exactly the same UTC open time
window = last LookbackPeriod complete rows of raw closes (no forward fill)
rho(X,Y) = sum((X-mean(X))*(Y-mean(Y))) / sqrt(sum((X-mean(X))^2)*sum((Y-mean(Y))^2))
constant column or insufficient rows => undefined (null)
levels: rho >= PositiveStrong/Medium/Weak => +3/+2/+1
        rho <= NegativeStrong/Medium/Weak => -3/-2/-1; otherwise 0
publish correlation, signed strength and SnapshotTime; no orders
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `5 Minutes` |
| `LookbackPeriod` | `100` |
| `PositiveWeak` | `0.3` |
| `PositiveMedium` | `0.5` |
| `PositiveStrong` | `0.7` |
| `NegativeWeak` | `-0.3` |
| `NegativeMedium` | `-0.5` |
| `NegativeStrong` | `-0.7` |
| `Securities` | `[]` |
