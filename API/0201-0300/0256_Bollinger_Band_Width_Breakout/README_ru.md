# Bollinger Band Width Breakout

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Торгует статистическими пробоями показателя Bollinger Bands; направление и выходы заданы формулами.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Индикаторы и всё статистическое окно должны сформироваться; вход требует ненулевого отклонения. Статистика включает текущий отсчёт и использует стандартное отклонение генеральной совокупности.

```text
n = AvgPeriod
k = Multiplier
P = SMA(C, BollingerLength)
x = 2 × BollingerDeviation × SD(C, BollingerLength)
ATR₀ = ATR(BollingerLength)[t₀]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > P
S: x > B+ ∧ C < P
X_L: x ≤ μ ∨ C ≤ E - StopMultiplier × ATR₀
X_S: x ≤ μ ∨ C ≥ E + StopMultiplier × ATR₀
```

n и k — параметры окна и множителя ниже.

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

Расстояние ATR фиксируется на сигнале входа. Стоп отсчитывается от фактической средней цены исполнения, проверяется по закрытию завершённых свечей и исполняется по рынку; сопровождения стопа нет. Тейк-профита нет.

## Параметры по умолчанию

```text
BollingerLength = 20
BollingerDeviation = 2.0
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopMultiplier = 2
```

## Исходный код

[C#](CS/BollingerWidthBreakoutStrategy.cs) | [Python](PY/bollinger_band_width_breakout_strategy.py)
