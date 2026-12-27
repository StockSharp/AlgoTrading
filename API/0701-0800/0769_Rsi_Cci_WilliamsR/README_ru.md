# RSI CCI Williams %R

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Все три осциллятора должны одновременно пройти свои пороги на одной завершённой свече. Вход только из нуля. Штатные локальные тейк-профит и стоп-лосс защищают фактические исполнения по bid/ask с рыночным выходом; по умолчанию прибыль 2%, убыток 1%, свеча 45 минут. Противоположные условия сами по себе не разворачивают открытую позицию.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Сигналы используют только новые завершённые свечи после готовности индикаторов и необходимых предыдущих наблюдений. Требуются разрешение на торговлю и завершение предыдущей заявки.

```text
R = RSI(C,RsiPeriod)
K = CCI(CciPeriod)
W = WilliamsR(WilliamsRPeriod)

L: R < RsiOversold ∧ K < CciOversold ∧ W < WilliamsOversold
S: R > RsiOverbought ∧ K > CciOverbought ∧ W > WilliamsOverbought
X_L: bid ≤ E×(1-StopLossPercent/100) ∨ bid ≥ E×(1+TakeProfitPercent/100)
X_S: ask ≥ E×(1+StopLossPercent/100) ∨ ask ≤ E×(1-TakeProfitPercent/100)
```

Вход разрешён из нулевой позиции при наличии разрешения на торговлю. Рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует повторную отправку.

## Параметры по умолчанию

```text
RsiPeriod = 14
CciPeriod = 20
WilliamsRPeriod = 14
RsiOversold = 30
RsiOverbought = 70
CciOversold = -100
CciOverbought = 100
WilliamsOversold = -80
WilliamsOverbought = -20
TakeProfitPercent = 2
StopLossPercent = 1
CandleType = 45 min
```

## Исходный код

[C#](CS/RsiCciWilliamsRStrategy.cs) | [Python](PY/rsi_cci_williams_r_strategy.py)
