# EMA 10 55 200 Long Only MTF — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Nur Long mit EMA10/55/200/500-Kreuzungen und abgeschlossener Tages-/Wochenbestätigung; Gegenkreuz oder 5%-Stopp schließt.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = flat && dailyEMA55>dailyEMA200 && weeklyEMA55>weeklyEMA200
    && ((crossUp(EMA10,EMA55) && H>EMA55) || crossUp(EMA55,EMA200) || crossUp(EMA10,EMA500))
exit = crossDown(EMA10,EMA200) || crossDown(EMA10,EMA500) || C<=A*(1-StopLossPercent/100)
higher frames: completed observations only
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Veröffentlichte Standards bleiben erhalten. Der enthaltene Monat 2024 erfüllt weder den Kalender 2025 noch 12×30 Tage oder 200 Wochen Vorlauf. Tests prüfen diese Grenzen und deklarieren verkürzte bzw. datumsverschobene Mechanikprofile.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `4 h` |
| `EmaLength1` | `10` |
| `EmaLength2` | `55` |
| `EmaLength3` | `200` |
| `EmaLength4` | `500` |
| `DailyCandleType` | `1 d` |
| `WeeklyCandleType` | `7 d` |
| `StopLossPercent` | `5` |
