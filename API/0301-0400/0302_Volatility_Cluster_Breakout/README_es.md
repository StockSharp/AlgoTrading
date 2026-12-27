# Volatility Cluster Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Toda la estadística móvil incluye la vela de señal; ATR usa suavizado Wilder del rango verdadero. Desde cero exige alta volatilidad y ruptura de banda simultáneas. Fija el cierre y ATR de la señal para el stop, sin moverlo con volatilidad posterior. CooldownBars=60 bloquea entradas tras una orden de señal, manteniendo todas las salidas activas; no hay objetivo ni stop móvil.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
M = SMA(C,PriceAvgPeriod)
σ = SD(C,PriceAvgPeriod)
A = ATR(AtrPeriod)
G = A ≥ 1.15 × SMA(A,2×AtrPeriod)
U = M + StdDevMultiplier × σ
D = M - StdDevMultiplier × σ
P_SL_long = C[t₀] - StopMultiplier × A[t₀]
P_SL_short = C[t₀] + StopMultiplier × A[t₀]

L: G ∧ A > 0 ∧ C ≥ U
S: G ∧ A > 0 ∧ C ≤ D
X_L: C ≤ M ∨ ¬G ∨ C ≤ P_SL_long
X_S: C ≥ M ∨ ¬G ∨ C ≥ P_SL_short
```

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

Los niveles de salida se comprueban solo al cierre de velas terminadas. Se cierra toda la posición real a mercado; un toque intravela no basta y no se garantiza ejecución en el nivel.

## Parámetros predeterminados

```text
PriceAvgPeriod = 20
AtrPeriod = 14
StdDevMultiplier = 2
StopMultiplier = 2
CooldownBars = 60
CandleType = 5 min
```

## Código fuente

[C#](CS/VolatilityClusterBreakoutStrategy.cs) | [Python](PY/volatility_cluster_breakout_strategy.py)
