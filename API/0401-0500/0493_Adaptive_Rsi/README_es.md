# Estrategia RSI Adaptativo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia RSI Adaptativo deriva un coeficiente de suavizado del Índice de Fuerza Relativa. Cuando el RSI se desvía del nivel neutro de 50, el coeficiente aumenta, haciendo que el RSI adaptativo siga el precio más de cerca. Cerca de 50, el coeficiente se reduce y la curva se suaviza. Se abre una posición larga cuando el RSI adaptativo sube, mientras que se abre una posición corta cuando baja.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
a := abs(RSI(Length)-50)/50
A[first_formed_RSI] := C
A[t] := a*C[t]+(1-a)*A[t-1]
L := slope[t-1]<=0 && slope[t]>0
S := slope[t-1]>=0 && slope[t]<0
opposite_slope_signal => reverse_full_position
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| Length | 14 |
| CooldownBars | 15 |

## Código fuente

- [C#](CS/AdaptiveRsiStrategy.cs)
- [Python](PY/adaptive_rsi_strategy.py)
