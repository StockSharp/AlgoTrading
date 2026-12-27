# Dskyz Adaptive Futures Elite — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Kreuzungen zweier adaptiver Kaufman-Mittelwerte, optional mit RSI- und EMA-Trendbestätigung.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
ER = abs(C-C[length])/sum(abs(priceChanges),length)
SC = (ER*(2/(FastSmoothing+1)-2/(SlowSmoothing+1))+2/(SlowSmoothing+1))^2
KAMA += SC*(C-KAMA)
long/short = fastKAMA/slowKAMA crossover with optional RSI/trend filters
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `FastSmoothing` | `2` |
| `SlowSmoothing` | `30` |
| `IsRsiFilterEnabled` | `true` |
| `RsiLength` | `14` |
| `RsiThreshold` | `50` |
| `IsTrendFilterEnabled` | `true` |
| `TrendLength` | `100` |
