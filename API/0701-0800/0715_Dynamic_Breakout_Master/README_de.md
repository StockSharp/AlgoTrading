# Dynamic Breakout Master — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Donchian-Ausbruch oder Rücktest mit Mittelwerten, RSI, Volumen, ATR und Sitzung; Kontorisiko geteilt durch Stoppabstand bestimmt Menge.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
breakout = C>max(previous highs) || C<min(previous lows)
retest = candle retests latest breakout boundary and closes beyond it
filters = MA direction && RsiOversold<RSI<RsiOverbought
    && ATR>AtrMultiplier && V>mean(previous volumes) && UTC session
quantity = floor(min(AccountSize*RiskPerTrade/100/(ATR*StopAtrMultiplier),MaxVolume)/VolumeStep)*VolumeStep
exit = ATR stop/trail || RewardRatio target || RSI extreme || adverse MA alignment
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `DonchianLength` | `20` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `Ma1IsEma` | `true` |
| `Ma2IsEma` | `true` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `0` |
| `VolumeLength` | `20` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `RiskPerTrade` | `1` |
| `RewardRatio` | `2` |
| `AccountSize` | `100000` |
| `StopAtrMultiplier` | `2` |
| `TrailingStopAtrMultiplier` | `2` |
