# Enhanced Ichimoku Cloud Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El intervalo de fechas es inclusivo y debe ser UTC. Tenkan/Kijun usan ventanas actuales, la nube ventanas terminadas Displacement barras atrás y la ruptura compara el máximo de una sola vela BreakoutLookback barras atrás. Los valores diarios exigen 252 velas. El archivo de un mes no permite ese calentamiento; las pruebas específicas usan un perfil declarado más corto y comprueban los valores originales por separado. Solo abre largos.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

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

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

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

## Código fuente

[C#](CS/EnhancedIchimokuCloudStrategy.cs) | [Python](PY/enhanced_ichimoku_cloud_strategy.py)
