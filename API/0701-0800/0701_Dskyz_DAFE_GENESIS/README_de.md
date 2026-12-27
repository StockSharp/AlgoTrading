# Dskyz DAFE GENESIS — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long bei SMA9>SMA30, RSI9>55 und EMA8>EMA21; umgekehrt mit RSI9<45 Short. Gegenläufige EMA schließt zuerst.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
long = SMA(C,9)>SMA(C,30) && RSI(C,9)>55 && EMA(C,8)>EMA(C,21)
short = SMA(C,9)<SMA(C,30) && RSI(C,9)<45 && EMA(C,8)<EMA(C,21)
exitLong = EMA(C,8)<EMA(C,21); exitShort = EMA(C,8)>EMA(C,21)
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastSmaLength` | `9` |
| `SlowSmaLength` | `30` |
| `RsiLength` | `9` |
| `LongRsi` | `55` |
| `ShortRsi` | `45` |
| `FastEmaLength` | `8` |
| `SlowEmaLength` | `21` |
