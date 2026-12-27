# Ichimoku Cloud Width Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Negocia el retorno de Ichimoku al intervalo móvil de desviación; las fórmulas indican la dirección y las salidas.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: (R− ∨ R+) ∧ C > max(A,B)
S: (R− ∨ R+) ∧ C < min(A,B)
X_L: x ≥ μ
X_S: x ≤ μ
```

n y k son los parámetros de ventana y multiplicador indicados abajo. R− / R+ representan el regreso desde debajo / encima de la banda anterior al intervalo actual, no una entrada mientras persiste el extremo.

A y B son los valores Senkou desplazados del indicador Ichimoku de StockSharp. No se entra cuando el precio está dentro de la nube.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

El stop nativo local parte del precio real ejecutado y del porcentaje indicado abajo. Vigila bid/ask y cierra toda la posición a mercado; el precio ejecutado puede diferir del disparador. No hay objetivo de beneficio. `StopLossPercent`.

## Parámetros predeterminados

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## Código fuente

[C#](CS/IchimokuCloudWidthMeanReversionStrategy.cs) | [Python](PY/ichimoku_cloud_width_mean_reversion_strategy.py)
