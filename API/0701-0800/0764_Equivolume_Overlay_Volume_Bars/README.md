# Equivolume Overlay Volume Bars Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A nontrading volume visualization module. AcceptCandle accepts only new finished candles; active, duplicate and older candles are ignored. Negative volume and inverted high/low are rejected. GetBoxes returns x, y, width, height and sign(close-open) for the latest VolumePeriod candles on a 1000×600 canvas. With a flat price range, y=300 and height=0; an empty window returns no boxes and average zero. RenderSvg produces a standalone SVG with green/red/gray rectangles. The ordinary chart subscription draws price candles; it does not display the custom box widths automatically. Reset and clone start with an empty window. This module submits no orders.

## Trading rules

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

## Default parameters

```text
VolumePeriod = 20
CandleType = 1 min
```

## Source

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
