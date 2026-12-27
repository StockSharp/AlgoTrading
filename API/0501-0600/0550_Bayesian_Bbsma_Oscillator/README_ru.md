# Стратегия Bayesian BBSMA Oscillator

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия оценивает вероятность пробоя следующей свечи вверх или вниз при помощи байесовской модели, построенной на базе полос Боллинджера и простой скользящей средней. Дополнительное подтверждение индикаторами Билла Уильямса (Accelerator и Alligator) может фильтровать сигналы. Когда вероятность пробоя вверх превышает порог, открывается длинная позиция. Высокая вероятность пробоя вниз приводит к открытию короткой позиции.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
levels := {BB.upper,BB.middle,SMA}
p_i := count(C>level_i)/(count(C>level_i)+count(C<level_i)), over BayesPeriod
sigma_up := product(p_i)/(product(p_i)+product(1-p_i)); sigma_down := inverse_odds
prime := sigma_up*sigma_down/(sigma_up*sigma_down+(1-sigma_up)*(1-sigma_down))
threshold := LowerThreshold/100
L/S := cross_up(sigma_up/down,threshold) || (cross_up(prime,threshold) && matching_probability_dominates)
IsBwConfirmationEnabled => matching_AO_AC_direction && O,C beyond shifted_SMMA_jaw
opposite_signal => reverse_full_position
undefined_denominator => no_signal
stop_loss := none; take_profit := none
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 5 min |
| BbSmaPeriod | 20 |
| BbStdDevMult | 2.5 |
| AoFast | 5 |
| AoSlow | 34 |
| AcFast | 5 |
| SmaPeriod | 20 |
| BayesPeriod | 20 |
| LowerThreshold | 15 |
| JawLength | 13 |
| IsBwConfirmationEnabled | false |

## Исходный код

- [C#](CS/BayesianBbsmaOscillatorStrategy.cs)
- [Python](PY/bayesian_bbsma_oscillator_strategy.py)
