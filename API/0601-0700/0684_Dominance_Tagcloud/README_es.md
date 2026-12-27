# Dominance Tagcloud — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Porcentajes explícitos sincronizados crean una nube reproducible sin solapamientos. Áreas proporcionales, geometría GetBox y SVG etiquetado; sin órdenes.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C# y Python publican los mismos resultados. Las observaciones terminadas se sincronizan por fecha de publicación. El módulo informa datos sin enviar órdenes.

Las series externas se suministran explícitamente como instrumentos distintos con significado y unidades indicados. Las ausencias no avanzan la señal conjunta. BTC/TON no representan historia real de VIX, EPU, dominancia o resultados.

Configure 1–20 instrumentos únicos. Cuota cero implica área cero; si faltara espacio, todos los rectángulos se reducen por igual. GetBox devuelve copia; porcentajes inválidos o suma >100 se rechazan.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
