# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Módulo de visualización de volumen sin negociación. AcceptCandle acepta solo velas nuevas terminadas; ignora activas, repetidas y antiguas. Rechaza volumen negativo y máximo inferior al mínimo. GetBoxes devuelve x, y, ancho, alto y signo(close-open) de las últimas VolumePeriod velas sobre 1000×600. Con rango de precio cero, y=300 y alto=0; una ventana vacía devuelve cero cajas y media cero. RenderSvg genera un SVG independiente con rectángulos verdes/rojos/grises. La suscripción normal dibuja velas de precio, sin mostrar automáticamente los anchos personalizados. Reinicio y clon comienzan vacíos. No envía órdenes.

## Reglas de negociación

```text
N = min(VolumePeriod, count)
W = 1000; H_svg = 600
V_sum = Σ(Vᵢ, i=1..N)
wᵢ = V_sum > 0 ? W × Vᵢ / V_sum : W/N
xᵢ = Σ(wⱼ, j<i)
P_min = min(Lᵢ); P_max = max(Hᵢ)
yᵢ = P_max > P_min ? (P_max-Hᵢ)/(P_max-P_min) × H_svg : 300
hᵢ = P_max > P_min ? (Hᵢ-Lᵢ)/(P_max-P_min) × H_svg : 0
LastVolumeAverage = V_sum/N
```

## Parámetros predeterminados

```text
VolumePeriod = 20
CandleType = 1 min
```

## Código fuente

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
