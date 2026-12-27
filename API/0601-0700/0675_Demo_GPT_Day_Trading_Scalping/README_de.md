# Demo GPT Day Trading Scalping — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Zwei bullische Kerzen mit strikter Kurslücke und Volumenbestätigung eröffnen nur Long; das umgekehrte Muster schließt vollständig. EMA, VWAP und Camarilla sind Referenzen.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
volumeHigh = V > mean(V[-VolumeLookback:-1])
long = prior(C>O) && C>O && O>prior(C) && volumeHigh
exitLong = prior(C<O) && C<O && O<prior(C) && volumeHigh
VWAP(day) = sum(((H+L+C)/3)*V) / sum(V)
H3,L3 = priorDayClose +/- 1.1*(priorDayHigh-priorDayLow)/4
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `VolumeLookback` | `20` |

