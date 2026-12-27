# Dual Phase Trend Regime — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Passt Volatilitätsregime periodisch neu an und kombiniert Regimewechsel mit wählbaren Kreuzungen von Regressionssteigungen.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
return = C/prior(C)-1
volatility = SMA(SD(return,VolatilityPeriod),Smoothing)
threshold = mean(last CurrentPeriod volatility), refit after RefitInterval intervening observations
highRegime = volatility>threshold
regimeSignal = regime changed ? sign(highRegime ? fastRegressionSlope : slowRegressionSlope) : 0
oscillatorSignal = cross(fastRegressionSlope-slowRegressionSlope,0)
SignalSource = Both | Regime | Oscillator
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `VolatilityPeriod` | `20` |
| `CurrentPeriod` | `50` |
| `RefitInterval` | `10` |
| `Smoothing` | `5` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `SignalSource` | `Both` |
| `TradeDirection` | `Both` |
