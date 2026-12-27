# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Visualisierungsmodul für Volumen ohne Handel. AcceptCandle akzeptiert nur neue abgeschlossene Kerzen; aktive, doppelte und ältere werden ignoriert. Negatives Volumen und Hoch unter Tief werden abgewiesen. GetBoxes liefert x, y, Breite, Höhe und Vorzeichen(close-open) der letzten VolumePeriod Kerzen auf 1000×600. Bei Preisspanne null sind y=300 und Höhe=0; ein leeres Fenster liefert keine Rechtecke und Mittelwert null. RenderSvg erzeugt ein eigenständiges SVG mit grünen/roten/grauen Rechtecken. Das normale Diagramm zeichnet Preiskerzen ohne automatische Darstellung eigener Breiten. Reset und Klon starten leer. Es werden keine Orders gesendet.

## Handelsregeln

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

## Standardparameter

```text
VolumePeriod = 20
CandleType = 1 min
```

## Quellcode

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
