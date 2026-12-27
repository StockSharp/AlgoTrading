# Z-Score Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La entrada exige que el precio vuelva a la banda con volumen elevado. El regreso desde abajo abre un largo y desde arriba un corto.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = ZScoreThreshold
x = C
z = (C - μ) / σ
F = V ≥ VolumeFactor × SMA(V, LookbackPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ F
S: R+ ∧ F
X_L: z ≥ -ExitThreshold
X_S: z ≤ ExitThreshold
```

n y k son los parámetros de ventana y multiplicador indicados abajo. R− / R+ representan el regreso desde debajo / encima de la banda anterior al intervalo actual, no una entrada mientras persiste el extremo.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

El stop y el objetivo de beneficio son simétricos. `StopLossPercent` fija ambas distancias y vale 2 % por defecto. La protección local parte del precio real de entrada, vigila las cotizaciones de compra y venta y cierra toda la posición a mercado. El precio ejecutado puede diferir del nivel de activación.

## Parámetros predeterminados

```text
LookbackPeriod = 20
ZScoreThreshold = 2.0
ExitThreshold = 0.3
VolumeFactor = 1.2
StopLossPercent = 2
CooldownBars = 100
CandleType = 5 min
```

## Código fuente

[C#](CS/ZScoreVolumeFilterStrategy.cs) | [Python](PY/zscore_volume_filter_strategy.py)
