# Double AI Super Trend Trading — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Beide SuperTrends und die zugehörigen Kurs-/Linien-WMAs müssen zustimmen; die erste ATR-Bandwende schließt zuerst.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
ST_i = SuperTrend(ATR(AtrPeriod_i),Multiplier_i)
long = ST_1.up && ST_2.up && WMA(C,WmaLength1)>WMA(ST_1.line,WmaLength1)
    && WMA(C,WmaLength2)>WMA(ST_2.line,WmaLength2)
short = mirrored conditions
exitLong = !ST_1.up; exitShort = ST_1.up
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `Multiplier1` | `3` |
| `AtrPeriod2` | `20` |
| `Multiplier2` | `4` |
| `WmaLength1` | `10` |
| `WmaLength2` | `20` |
