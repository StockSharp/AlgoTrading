# Entry Fragger Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Считаются последовательные тела свечей до сигнала. Условие продажи намеренно требует закрытия красной свечи выше верхнего облака, как задано этой стратегией. IsReverseEnabled=false закрывает противоположную позицию вместо разворота; последующий вход из нуля разрешён.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
F = EMA(C,EmaPeriod)
U = F + SD(C,DeviationPeriod)/4
N_red = consecutive(C < O)[t−1]
N_green = consecutive(C > O)[t−1]

L: N_red ≥ BuySignalAccuracy ∧ C[t−1] < F[t−1] ∧ C > O ∧ C > U
S: N_green ≥ SellSignalAccuracy ∧ C[t−1] > O[t−1] ∧ C < O ∧ C > U
X_L: S
X_S: L
```

Противоположный сигнал доводит фактическую позицию до полного Volume другого знака; разворот +Volume в -Volume требует заявки на 2 × Volume. Повторный сигнал того же направления не наращивает позицию.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

```text
BuySignalAccuracy = 2
SellSignalAccuracy = 2
EmaPeriod = 50
DeviationPeriod = 20
IsReverseEnabled = true
CandleType = 1 min
```

## Исходный код

[C#](CS/EntryFraggerStrategy.cs) | [Python](PY/entry_fragger_strategy.py)
