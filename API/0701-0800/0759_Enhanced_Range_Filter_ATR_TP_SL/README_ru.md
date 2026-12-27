# Enhanced Range Filter Strategy with ATR TP/SL

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Адаптивный фильтр инициализируется ценой закрытия после формирования обеих EMA диапазона. Вход требует пересечения фильтра вместе со всеми условиями объёма, RSI, EMA и ATR. Расстояния ATR фиксируются на сигнале, уровни стопа и тейк-профита затем отсчитываются от фактического среднего исполнения. Это проверки закрытий свечей, а не штатные внутрисвечные стоп-заявки.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
d[t] = |C[t]-C[t−1]|
r[t] = RangeMultiplier × EMA(EMA(d,RangePeriod),2×RangePeriod−1)
f[t] = C[t] > f[t−1] ? max(f[t−1],C[t]-r[t]) : min(f[t−1],C[t]+r[t])
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ RsiLower ≤ RSI(C,RsiPeriod) ≤ RsiUpper ∧ A > MinimumAtrRatio × SMA(A,AtrAveragePeriod)
D_SL = StopLossMultiplier × A[t₀]
D_TP = TakeProfitMultiplier × A[t₀]

L: G ∧ C[t−1] ≤ f[t−1] ∧ C[t] > f[t] ∧ EMA(C,FastEmaPeriod) > EMA(C,SlowEmaPeriod)
S: G ∧ C[t−1] ≥ f[t−1] ∧ C[t] < f[t] ∧ EMA(C,FastEmaPeriod) < EMA(C,SlowEmaPeriod)
X_L: C ≤ E - D_SL ∨ C ≥ E + D_TP
X_S: C ≥ E + D_SL ∨ C ≤ E - D_TP
```

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

Уровни выхода проверяются только по закрытию завершённой свечи. Выход — рыночная заявка на всю фактическую позицию; одного касания внутри свечи недостаточно, исполнение по самому уровню не гарантируется.

## Параметры по умолчанию

```text
RangePeriod = 20
RangeMultiplier = 2
AtrPeriod = 14
RsiPeriod = 14
RsiLower = 40
RsiUpper = 60
FastEmaPeriod = 9
SlowEmaPeriod = 21
VolumePeriod = 20
AtrAveragePeriod = 20
MinimumAtrRatio = 1
TakeProfitMultiplier = 3
StopLossMultiplier = 1.5
CandleType = 1 min
```

## Исходный код

[C#](CS/EnhancedRangeFilterAtrTpSlStrategy.cs) | [Python](PY/enhanced_range_filter_atr_tp_sl_strategy.py)
