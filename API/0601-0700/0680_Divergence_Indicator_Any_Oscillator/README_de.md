# Divergence Indicator Any Oscillator — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Erkennt reguläre und optional versteckte Preis/RSI-Divergenzen bestätigter Pivots im zulässigen Abstand.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
regularBull = pivotLow<previousLow && RSI>previousRSI
hiddenBull = pivotLow>previousLow && RSI<previousRSI
regularBear = pivotHigh>previousHigh && RSI<previousRSI
hiddenBear = pivotHigh<previousHigh && RSI>previousRSI
MinRange<=distance<=MaxRange; hidden signals require IsHiddenEnabled
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinRange` | `5` |
| `MaxRange` | `60` |
| `RsiLength` | `14` |
| `IsHiddenEnabled` | `true` |
