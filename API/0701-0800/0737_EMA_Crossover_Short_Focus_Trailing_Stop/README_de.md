# EMA Crossover Short Focus Trailing Stop — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA13≥33 Long, sonst Short; asymmetrische Ausstiege EMA13/33 und EMA13/25 sowie aktivierter Nachlauf in Preisticks.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = EMA13>=EMA33; short = EMA13<EMA33
exitLong = EMA13<EMA33; exitShort = EMA13>EMA25
trailActive = favorable(bestClose-A)>=TrailOffset*PriceStep
trailExit = adverse(bestClose-C)>=TrailDistance*PriceStep
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `ShortEmaLength` | `13` |
| `MidEmaLength` | `25` |
| `LongEmaLength` | `33` |
| `TrailDistance` | `10` |
| `TrailOffset` | `2` |
