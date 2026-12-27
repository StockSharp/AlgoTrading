# Ema Cross Macd Session Start — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA-Kreuzungen mit MACD; erste UTC-Sitzungskerze kann ausgerichtet einsteigen. Gegenkreuz oder Sitzungsende schließt, auch über Nacht.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
MACDHistogram = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)-EMA(MACD,MacdSignalPeriod)
long = UTC session && (fast/slow EMA up-cross || first session candle already bullish) && histogram>0
short = mirrored; exit = adverse fast/slow EMA cross || outside session
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `5 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `SessionStartHour` | `9` |
| `SessionEndHour` | `18` |
