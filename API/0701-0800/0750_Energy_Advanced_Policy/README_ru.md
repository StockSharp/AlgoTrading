# Energy Advanced Policy Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Политический фильтр получает ручной NewsSentiment. Опциональное обнаружение — локальная эвристика цены и объёма: сильное изменение при объёме выше среднего предыдущих BbLength свечей заменяет настроение знаком движения. Новости не загружаются, внешние политические события не распознаются.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
F = EMA(C,FastLength)
Q = EMA(C,SlowLength)
R = RSI(C,RsiLength)
P = SMA(C,BbLength)
W = 200 × BbMult × SD(C,BbLength) / P
V₋ = mean(V[t−BbLength .. t−1])
Δ = 100 × (C[t]/C[t−1] - 1)
s = NewsSentiment
IsPolicyDetectionEnabled ∧ V > PolicyVolumeThreshold × V₋ ∧ |Δ| > PolicyPriceThreshold ⇒ s = sign(Δ)

L: F > Q ∧ R < RsiOverbought ∧ P > 0 ∧ W > BbSqueezePercent ∧ (¬IsNewsFilterEnabled ∨ s > 0)
S: —
X_L: R > RsiOverbought ∨ F ≤ Q
X_S: —
```

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

```text
FastLength = 21
SlowLength = 55
RsiLength = 14
RsiOverbought = 70
BbLength = 20
BbMult = 2
BbSqueezePercent = 1
NewsSentiment = 0
IsNewsFilterEnabled = false
IsPolicyDetectionEnabled = false
PolicyVolumeThreshold = 2
PolicyPriceThreshold = 1
CandleType = 1 min
```

## Исходный код

[C#](CS/EnergyAdvancedPolicyStrategy.cs) | [Python](PY/energy_advanced_policy_strategy.py)
