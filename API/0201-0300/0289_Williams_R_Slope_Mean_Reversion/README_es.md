# Williams R Slope Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Negocia el retorno de Williams %R al intervalo móvil de desviación; las fórmulas indican la dirección y las salidas.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
I[t] = WilliamsR(WilliamsRPeriod)
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ I ≤ LongWilliamsLevel
S: R+ ∧ I ≥ ShortWilliamsLevel
X_L: x ≥ μ
X_S: x ≤ μ
```

n y k son los parámetros de ventana y multiplicador indicados abajo. R− / R+ representan el regreso desde debajo / encima de la banda anterior al intervalo actual, no una entrada mientras persiste el extremo.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

El stop nativo local parte del precio real ejecutado y del porcentaje indicado abajo. Vigila bid/ask y cierra toda la posición a mercado; el precio ejecutado puede diferir del disparador. No hay objetivo de beneficio. `StopLossPercent`.

## Parámetros predeterminados

```text
WilliamsRPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
LongWilliamsLevel = -80
ShortWilliamsLevel = -20
CandleType = 5 min
```

## Código fuente

[C#](CS/WilliamsRSlopeMeanReversionStrategy.cs) | [Python](PY/williams_r_slope_mean_reversion_strategy.py)
