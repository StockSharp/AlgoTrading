# Aurora Divergence — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Divergierende Preis/OBV-Regressionssteigungen mit abgeschlossener höherer MA sowie z-Score-/ATR-Filtern; Absicherung, maximale Dauer und Pause.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
OBV += sign(C-prior(C))*V
long = slope(C,Lookback)<0 && slope(OBV,Lookback)>0
    && (!IsHtfFilterEnabled || C>completedHTFSMA)
    && (!UseZFilter || z(C,ZLength)<=-ZThreshold) && ATR>AtrThreshold
short = mirrored conditions
exit = ATR stop/target || barsHeld>=MaxBarsInTrade
nextEntry = postExitAcceptedBars>=CooldownBars
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `Lookback` | `20` |
| `ZLength` | `20` |
| `ZThreshold` | `1` |
| `UseZFilter` | `false` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `AtrLength` | `14` |
| `AtrThreshold` | `0` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
| `MaxBarsInTrade` | `50` |
| `CooldownBars` | `5` |
| `IsHtfFilterEnabled` | `true` |
