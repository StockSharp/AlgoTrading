# Parabolic SAR Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Negocia rupturas estadísticas de Parabolic SAR; las fórmulas indican la dirección y las salidas.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SAR(Acceleration, step=0.02, max=MaxAcceleration)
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

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
Acceleration = 0.02
MaxAcceleration = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Código fuente

[C#](CS/ParabolicSarDistanceBreakoutStrategy.cs) | [Python](PY/parabolic_sar_distance_breakout_strategy.py)
