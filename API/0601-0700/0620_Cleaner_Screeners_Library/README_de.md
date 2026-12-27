# Bereinigtes Screener-Bibliothek

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der Screener bewertet RSI für jedes ausgewählte Instrument getrennt und veröffentlicht Richtung und Stärke. Er unterstützt ein bis sieben Instrumente und erzeugt keine Handelsorders.

## Berechnungs- und Ausführungsregeln

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
