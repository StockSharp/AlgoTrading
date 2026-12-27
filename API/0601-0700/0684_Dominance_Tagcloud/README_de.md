# Dominance Tagcloud — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Explizite synchronisierte Dominanzanteile erzeugen eine reproduzierbare Wolke ohne Überschneidungen. Proportionale Flächen, GetBox-Geometrie und beschriftetes SVG; keine Orders.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C# und Python veröffentlichen dieselben Ergebnisse. Abgeschlossene Beobachtungen werden nach Veröffentlichungszeit synchronisiert. Das Modul meldet Daten ohne Handelsorders.

Externe Reihen sind ausdrücklich als unterschiedliche Instrumente mit angegebenen Einheiten bereitzustellen. Fehlende Werte schreiben das gemeinsame Signal nicht fort. BTC/TON liefern keine echte VIX-, EPU-, Dominanz- oder Ergebnisgeschichte.

1–20 eindeutige Instrumente konfigurieren. Nullanteile haben Nullfläche; bei Platzmangel werden alle Kästen gleich skaliert. GetBox liefert Kopie; ungültige Anteile oder Summe >100 werden abgelehnt.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
