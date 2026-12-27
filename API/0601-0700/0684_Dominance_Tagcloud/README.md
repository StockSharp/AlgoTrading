# Dominance Tagcloud — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Explicit synchronized dominance percentages produce a reproducible nonoverlapping tag cloud. Rectangle areas remain proportional to shares. GetBox returns geometry and RenderSvg renders labeled rectangles. This module never submits trading orders.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C# and Python expose the same calculated outputs. Finished observations are synchronized by their published time. This module reports data and submits no trading orders.

External inputs must be supplied explicitly as distinct securities publishing the stated series in the stated units. Missing observations do not advance a joined signal. The BTC/TON mechanics fixtures do not provide real VIX, EPU, dominance or earnings history.

Configure 1–20 unique dominance securities. Zero shares have zero area. If seeded placement cannot fit every rectangle, the same scale reduction is applied to all boxes, preserving area ratios. GetBox returns a copy. Out-of-range shares or a total above 100 are refused.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
