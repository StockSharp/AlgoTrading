# Seasonality Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SeasonalityHistoryFile es obligatorio: CSV UTF-8 con cabecera SecurityId,Month,Open,Close. Month usa yyyy-MM, punto decimal y precios positivos. Meses duplicados del instrumento elegido o filas inválidas impiden el arranque; se ignoran otros instrumentos. S promedia rendimientos del mismo mes de años anteriores dentro de SeasonalityLookbackYears=10, con al menos MinimumSeasonalSamples=2; excluye el año actual y el futuro. El umbral 0.5 está en puntos porcentuales. Momentum debe formarse antes de alimentar su SMA; sin historia estacional suficiente no entra. Todas las decisiones de señal, incluidas salidas, respetan 120 velas de pausa tras una orden; el stop nativo local separado del 2% sigue activo. Aporte observaciones mensuales reales, no una tabla fija de puntuaciones.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

El stop nativo local parte del precio real ejecutado y del porcentaje indicado abajo. Vigila bid/ask y cierra toda la posición a mercado; el precio ejecutado puede diferir del disparador. No hay objetivo de beneficio. `StopLossPercent`.

## Parámetros predeterminados

```text
SeasonalityHistoryFile = CSV UTF-8 obligatorio
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Código fuente

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
