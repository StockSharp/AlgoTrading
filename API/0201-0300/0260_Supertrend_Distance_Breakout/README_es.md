# Supertrend Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia mide por separado las distancias por encima y por debajo de Supertrend. Entra cuando la distancia supera su banda y sale cuando cae por debajo de la media de ese lado.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SuperTrend(SupertrendPeriod, SupertrendMultiplier)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n y k son los parámetros de ventana y multiplicador indicados abajo.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

El stop del 2 % sigue activo aunque la distancia se mantenga por encima de la media. La protección local parte del precio real de entrada, vigila las cotizaciones de compra y venta y cierra toda la posición a mercado. El precio ejecutado puede diferir del nivel de activación.

## Parámetros predeterminados

```text
SupertrendPeriod = 10
SupertrendMultiplier = 3
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Código fuente

[C#](CS/SupertrendDistanceBreakoutStrategy.cs) | [Python](PY/supertrend_distance_breakout_strategy.py)
