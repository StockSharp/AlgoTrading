# Dual Momentum — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Wechselt anhand absoluter/relativer Rendite zwischen Risiko- und Schutzanlage; erst altes Bein vollständig schließen, danach neu kaufen. Nur Long.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
riskyMomentum = riskyClose/riskyClose[Period]-1
safeMomentum = safeClose/safeClose[Period]-1
chooseRisky = riskyMomentum>0 && riskyMomentum>safeMomentum
rotation = sell entire old actual long; wait for completion; buy selected asset on next joined observation
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Externe Reihen sind ausdrücklich als unterschiedliche Instrumente mit angegebenen Einheiten bereitzustellen. Fehlende Werte schreiben das gemeinsame Signal nicht fort. BTC/TON liefern keine echte VIX-, EPU-, Dominanz- oder Ergebnisgeschichte.

Veröffentlichte Standards bleiben erhalten. Der enthaltene Monat 2024 erfüllt weder den Kalender 2025 noch 12×30 Tage oder 200 Wochen Vorlauf. Tests prüfen diese Grenzen und deklarieren verkürzte bzw. datumsverschobene Mechanikprofile.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `30 d` |
| `Period` | `12` |
| `SafeSecurity` | `null` |
