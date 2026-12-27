# Dskyz AI Adaptive Regime Beginners — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA-Ausrichtung benötigt ADX; ATR-Stopp und Ziel haben vor der Trendumkehr Vorrang.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = EMA(C,FastEmaLength)>EMA(C,SlowEmaLength) && ADX>=AdxThreshold
short = mirrored conditions
stopDistance = ATR*StopAtrMultiplier; targetDistance = ATR*ProfitAtrMultiplier
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `AdxPeriod` | `14` |
| `AdxThreshold` | `20` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
