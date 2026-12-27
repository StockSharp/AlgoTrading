# Dual Selector V2 Cryptogyani — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Modus 1: SMA-Kreuzung und fester/nachlaufender Gewinn. Modus 2: abgeschlossene höhere SMA, einmaliger Teilgewinn und ATR-Stopp des Rests.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
entry = crossUp(SMA(C,FastLength),SMA(C,SlowLength))
selector1Exit = fixed A*(1+TakeProfitPercent/100)
    OR activated bestClose*(1-TrailingProfitPercent/100)
selector2Entry = entry && C>completedHTFSMA
selector2Exit = one partial profit at A*(1+TakeProfitPercent/100), then ATR stop
partialRemaining = floor(position*(1-PartialProfitPercent/100)/VolumeStep)*VolumeStep
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `StrategySelector` | `1` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `IsTrailingProfitEnabled` | `false` |
| `TakeProfitPercent` | `2` |
| `TrailingProfitPercent` | `1` |
| `PartialProfitPercent` | `50` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
