# Parabolic SAR Distance Breakout

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Торгует статистическими пробоями показателя Parabolic SAR; направление и выходы заданы формулами.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Индикаторы и всё статистическое окно должны сформироваться; вход требует ненулевого отклонения. Статистика включает текущий отсчёт и использует стандартное отклонение генеральной совокупности.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SAR(Acceleration, step=0.02, max=MaxAcceleration)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n и k — параметры окна и множителя ниже.

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

```text
Acceleration = 0.02
MaxAcceleration = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Исходный код

[C#](CS/ParabolicSarDistanceBreakoutStrategy.cs) | [Python](PY/parabolic_sar_distance_breakout_strategy.py)
