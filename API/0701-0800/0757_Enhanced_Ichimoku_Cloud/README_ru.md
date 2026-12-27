# Enhanced Ichimoku Cloud Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Диапазон дат включительный, даты должны быть UTC. Tenkan/Kijun используют текущие окна, облако — окна со сдвигом Displacement назад; пробой сравнивает один максимум свечи BreakoutLookback баров назад. Дневные настройки требуют 252 свечи до торговли. Месячного архива недостаточно для штатного прогрева: отдельные тесты используют явно укороченный профиль, отдельно проверяя неизменные значения по умолчанию. Открываются только длинные позиции.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
mid(n,t) = (max(H[t−n+1..t]) + min(L[t−n+1..t])) / 2
T = mid(ConversionPeriods,t)
K = mid(BasePeriods,t)
A = (mid(ConversionPeriods,t−Displacement) + mid(BasePeriods,t−Displacement)) / 2
B = mid(LaggingSpan2Periods,t−Displacement)
F = EMA(C,EmaPeriod)
active = StartDate ≤ OpenTime ≤ EndDate

L: active ∧ T > K ∧ A > B ∧ C > H[t−BreakoutLookback] ∧ C > F
S: —
X_L: ¬active ∨ T < K
X_S: —
```

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

```text
ConversionPeriods = 7
BasePeriods = 211
LaggingSpan2Periods = 120
Displacement = 41
EmaPeriod = 171
BreakoutLookback = 25
StartDate = 2018-01-01 UTC
EndDate = 2069-12-31 UTC
CandleType = 1 d
```

## Исходный код

[C#](CS/EnhancedIchimokuCloudStrategy.cs) | [Python](PY/enhanced_ichimoku_cloud_strategy.py)
