# Dskyz DAFE Adaptive Regime Quant Machine Pro — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

ADX trennt Trend und Seitwärtsphase; Kerzenmuster an Unterstützung/Widerstand benötigen MA oder Bollinger und ATR-Absicherung.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
trendRegime = ADX(AdxPeriod)>=AdxThreshold
support/resistance = preceding SupportResistanceLength low/high
bullPattern = green engulfing || lowerWick>=2*body
bearPattern = red engulfing || upperWick>=2*body
long = bullPattern && L<=support+NearAtr*ATR
    && (trendRegime ? C>SMA(C,MaLength) : L<=BB.lower)
short = mirrored conditions; stop/target distances = ATR*[StopAtrMultiplier,ProfitAtrMultiplier]
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `MaLength` | `50` |
| `AtrPeriod` | `14` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25` |
| `SupportResistanceLength` | `20` |
| `NearAtr` | `1` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
