# EMA Shift Parallel — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Verschobene schnelle EMA trennt Long/Short; unabhängige Schalter, seitenspezifische Stopps/Nachlauf ab Ausführung und optionaler Gegenausstieg.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
longLine = fastEMA*(1-LongShiftPercent/100)
shortLine = fastEMA*(1+ShortShiftPercent/100)
long = IsLongEnabled && crossUp(longLine,slowEMA)
short = IsShortEnabled && crossDown(shortLine,slowEMA)
stop = A*sideStopPercent/100
trailActive = favorable(bestClose-A)>=A*sideTrailingActivationPercent/100
trailDistance = A*sideTrailingOffsetPercent/100
exit = stop || activated trail || (IsCloseSignalEnabled && adverse side-line cross)
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `FastEmaLength` | `10` |
| `SlowEmaLength` | `30` |
| `LongShiftPercent` | `0.1` |
| `ShortShiftPercent` | `0.1` |
| `LongStopPercent` | `2` |
| `ShortStopPercent` | `2` |
| `LongTrailingActivationPercent` | `1` |
| `ShortTrailingActivationPercent` | `1` |
| `LongTrailingOffsetPercent` | `0.5` |
| `ShortTrailingOffsetPercent` | `0.5` |
| `IsCloseSignalEnabled` | `true` |
