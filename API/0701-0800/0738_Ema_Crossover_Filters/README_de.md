# Ema Crossover Filters — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA100/200-Kreuzung mit EMA9/50-Filter; Gegenkreuz EMA100/50 schließt zuerst.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = crossUp(EMA100,EMA200) && EMA9>EMA50
short = crossDown(EMA100,EMA200) && EMA9<EMA50
exitLong = crossDown(EMA100,EMA50); exitShort = crossUp(EMA100,EMA50)
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `9` |
| `FilterEmaLength` | `50` |
| `MediumEmaLength` | `100` |
| `SlowEmaLength` | `200` |
