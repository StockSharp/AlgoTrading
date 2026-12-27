# Correlation Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Requiere dos instrumentos distintos con el mismo marco de velas. Solo cierres terminados con OpenTime igual alimentan la correlación de Pearson de niveles de precio; se descartan barras antiguas sin pareja cuando ambos flujos las superan. La divergencia compara rendimientos relativos consecutivos de pares coincidentes. Solo negocia el instrumento principal, sin cobertura de dos patas. El segundo flujo es obligatorio, no un índice externo descargado automáticamente. La estadística usa la ventana móvil completa actual y desviación poblacional.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
a[t],b[t]: equal OpenTime
q = Pearson(a,b,CorrelationPeriod)
μ = mean(q,LookbackPeriod)
σ = SD(q,LookbackPeriod)
z = σ > 0 ? (q-μ)/σ : 0
D = a[t]/a[t−1] - b[t]/b[t−1]
R = z[t−1] < -DeviationThreshold ∧ z[t] ≥ -DeviationThreshold

L: R ∧ D ≤ -DivergenceThreshold
S: R ∧ D ≥ DivergenceThreshold
X_L: z ≥ -ExitThreshold ∨ D ≥ -DivergenceThreshold/2
X_S: z ≥ -ExitThreshold ∨ D ≤ DivergenceThreshold/2
```

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

El stop nativo local parte del precio real ejecutado y del porcentaje indicado abajo. Vigila bid/ask y cierra toda la posición a mercado; el precio ejecutado puede diferir del disparador. No hay objetivo de beneficio. `StopLossPercent`.

## Parámetros predeterminados

```text
Security2Id = Paths.HistoryDefaultSecurity2
CorrelationPeriod = 20
LookbackPeriod = 20
DeviationThreshold = 2
ExitThreshold = 0.15
DivergenceThreshold = 0.003
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Código fuente

[C#](CS/CorrelationMeanReversionStrategy.cs) | [Python](PY/correlation_mean_reversion_strategy.py)
