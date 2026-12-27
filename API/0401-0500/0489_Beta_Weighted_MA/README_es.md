# Estrategia de MA Ponderada por Beta

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia Beta Weighted MA (BWMA) utiliza una distribución Beta para ponderar los precios recientes, produciendo una media móvil cuyo retraso y suavidad pueden ajustarse con los parámetros alpha y beta. La estrategia entra en una posición larga cuando el precio cruza por encima de la BWMA y en una posición corta cuando el precio cruza por debajo.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
x[j] := (j+0.5)/Length
w[j] := x[j]^(Alpha-1)*(1-x[j])^(Beta-1)
BetaMA := sum(C[t-j]*w[j])/sum(w)
Alpha>0; Beta>0
L := cross_up(C,BetaMA)
S := cross_down(C,BetaMA)
opposite_signal => reverse_full_position
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| Length | 50 |
| Alpha | 3 |
| Beta | 3 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/BetaWeightedMaStrategy.cs)
- [Python](PY/beta_weighted_ma_strategy.py)
