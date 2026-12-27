# Entry Fragger Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cuenta cuerpos consecutivos anteriores a la señal. La regla corta exige deliberadamente que la vela roja cierre por encima de la nube superior. Con IsReverseEnabled=false se cierra la posición opuesta sin invertirla; sigue siendo posible una entrada posterior desde cero.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
F = EMA(C,EmaPeriod)
U = F + SD(C,DeviationPeriod)/4
N_red = consecutive(C < O)[t−1]
N_green = consecutive(C > O)[t−1]

L: N_red ≥ BuySignalAccuracy ∧ C[t−1] < F[t−1] ∧ C > O ∧ C > U
S: N_green ≥ SellSignalAccuracy ∧ C[t−1] > O[t−1] ∧ C < O ∧ C > U
X_L: S
X_S: L
```

La señal opuesta lleva la posición real al Volume completo contrario; pasar de +Volume a -Volume exige 2 × Volume. Las señales del mismo sentido no aumentan exposición.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
BuySignalAccuracy = 2
SellSignalAccuracy = 2
EmaPeriod = 50
DeviationPeriod = 20
IsReverseEnabled = true
CandleType = 1 min
```

## Código fuente

[C#](CS/EntryFraggerStrategy.cs) | [Python](PY/entry_fragger_strategy.py)
