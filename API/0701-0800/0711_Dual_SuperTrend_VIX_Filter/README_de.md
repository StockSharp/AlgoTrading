# Dual SuperTrend VIX Filter — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Zwei SuperTrends mit explizitem VIX: Long über Mittelwert, Short über Mittelwert plus Abweichung bei steigendem VIX. Jede Wende schließt.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = both SuperTrends up && (!UseVixFilter || VIX>mean(VIX,Lookback))
short = both SuperTrends down && (!UseVixFilter ||
    VIX>mean+StdDevMultiplier*SD && VIX>VIX[TrendPeriod])
exitLong = either SuperTrend down; exitShort = either SuperTrend up
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Externe Reihen sind ausdrücklich als unterschiedliche Instrumente mit angegebenen Einheiten bereitzustellen. Fehlende Werte schreiben das gemeinsame Signal nicht fort. BTC/TON liefern keine echte VIX-, EPU-, Dominanz- oder Ergebnisgeschichte.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `SupertrendLength1` | `13` |
| `SupertrendMultiplier1` | `3.5` |
| `SupertrendLength2` | `8` |
| `SupertrendMultiplier2` | `5` |
| `UseVixFilter` | `true` |
| `VixSecurity` | `null` |
| `Lookback` | `252` |
| `TrendPeriod` | `10` |
| `StdDevMultiplier` | `1` |
| `EnableLong` | `true` |
| `EnableShort` | `true` |
