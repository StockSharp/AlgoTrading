# Ichimoku Cloud Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cuando la nube de Ichimoku se ensancha de forma excepcional, un cierre por encima abre un largo y uno por debajo abre un corto. Dentro de la nube no hay entrada.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = AvgPeriod
k = Multiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > max(A,B)
S: x > B+ ∧ C < min(A,B)
X_L: x ≤ μ
X_S: x ≤ μ
```

n y k son los parámetros de ventana y multiplicador indicados abajo.

A y B son los valores Senkou desplazados del indicador Ichimoku de StockSharp. No se entra cuando el precio está dentro de la nube.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

El stop se sitúa a `StopLoss` % y el objetivo de beneficio al 2 %. La protección local parte del precio real de entrada, vigila las cotizaciones de compra y venta y cierra toda la posición a mercado. El precio ejecutado puede diferir del nivel de activación.

## Parámetros predeterminados

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopLoss = 2.0
```

## Código fuente

[C#](CS/IchimokuWidthBreakoutStrategy.cs) | [Python](PY/ichimoku_width_breakout_strategy.py)
