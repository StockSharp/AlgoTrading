# Estrategia de Oscilador Bayesian BBSMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia estima la probabilidad de que la siguiente vela rompa hacia arriba o hacia abajo usando un modelo Bayesian construido a partir de Bollinger Bands y una media móvil simple. La confirmación opcional de los indicadores Accelerator y Alligator de Bill Williams puede filtrar las señales. Cuando la probabilidad de una ruptura alcista supera el umbral, se abre una operación larga. Una alta probabilidad de ruptura bajista activa un corto.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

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

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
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

## Código fuente

- [C#](CS/BayesianBbsmaOscillatorStrategy.cs)
- [Python](PY/bayesian_bbsma_oscillator_strategy.py)
