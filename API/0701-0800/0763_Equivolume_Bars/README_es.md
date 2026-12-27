# Equivolume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El denominador suma las Lookback velas anteriores, sin la actual. No entra con denominador cero ni con doji. La salida tiene prioridad: una misma vela no puede cerrar y reabrir.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
V₋ = Σ(V[t−j], j=1..Lookback)
r = V[t] / V₋

L: r > VolumeThreshold ∧ C > O
S: r > VolumeThreshold ∧ C < O
X_L: r < VolumeThreshold ∨ C < O
X_S: r < VolumeThreshold ∨ C > O
```

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
Lookback = 20
VolumeThreshold = 0.1
CandleType = 1 min
```

## Código fuente

[C#](CS/EquivolumeBarsStrategy.cs) | [Python](PY/equivolume_bars_strategy.py)
