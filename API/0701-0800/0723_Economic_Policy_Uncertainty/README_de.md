# Economic Policy Uncertainty — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SMA2 eines expliziten EPU-Index überschreitet 187 zum Kauf; zehn akzeptierte Beobachtungen später wird Long geschlossen.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
policyMean = SMA(explicit EPU index,SmaLength)
long = flat && crossUp(policyMean,Threshold)
exitLong = ExitPeriods subsequent accepted joined observations
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Externe Reihen sind ausdrücklich als unterschiedliche Instrumente mit angegebenen Einheiten bereitzustellen. Fehlende Werte schreiben das gemeinsame Signal nicht fort. BTC/TON liefern keine echte VIX-, EPU-, Dominanz- oder Ergebnisgeschichte.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 d` |
| `SmaLength` | `2` |
| `Threshold` | `187` |
| `ExitPeriods` | `10` |
| `PolicySecurity` | `null` |
