# Enhanced Market Structure Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Свинг-экстремумы исключают текущую свечу. Снятие экстремума пробивает прежнюю границу внутри свечи и закрывается обратно за ней. Одновременно требуются направление EMA, RSI относительно 50, знак гистограммы MACD, объём выше среднего и минимальный диапазон относительно ATR.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
P_H = max(H[t−SwingLength .. t−1])
P_L = min(L[t−SwingLength .. t−1])
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
R = RSI(C,RsiPeriod)
M = MACD(MacdFast,MacdSlow) - Signal(MacdSignal)
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ H-L ≥ MinimumAtrRatio × A

L: G ∧ (C > P_H ∨ (L < P_L ∧ C > P_L)) ∧ F > Q ∧ R > 50 ∧ M > 0
S: G ∧ (C < P_L ∨ (H > P_H ∧ C < P_H)) ∧ F < Q ∧ R < 50 ∧ M < 0
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

Противоположный сигнал доводит фактическую позицию до полного Volume другого знака; разворот +Volume в -Volume требует заявки на 2 × Volume. Повторный сигнал того же направления не наращивает позицию.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

```text
SwingLength = 10
AtrPeriod = 14
RsiPeriod = 14
FastEmaPeriod = 12
SlowEmaPeriod = 26
MacdFast = 12
MacdSlow = 26
MacdSignal = 9
VolumePeriod = 20
MinimumAtrRatio = 0.5
CandleType = 1 h
```

## Исходный код

[C#](CS/EnhancedMarketStructureStrategy.cs) | [Python](PY/enhanced_market_structure_strategy.py)
