# Dynamic Volatility Differential Model — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Explizite implizite minus annualisierte realisierte Volatilität: Einstieg jenseits ±7,1 vorheriger Abweichungen, Ausstieg am Nullkreuz.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
HV = 100*sqrt(AnnualizationPeriods)*SD(log(C/prior(C)),Length)
D = externalIVPercent-HV
bound = StdevMultiplier*SD(previous Length differentials)
long = flat && D>bound; short = flat && D<-bound
exitLong = crossDown(D,0); exitShort = crossUp(D,0)
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Externe Reihen sind ausdrücklich als unterschiedliche Instrumente mit angegebenen Einheiten bereitzustellen. Fehlende Werte schreiben das gemeinsame Signal nicht fort. BTC/TON liefern keine echte VIX-, EPU-, Dominanz- oder Ergebnisgeschichte.

105120 Beobachtungen entsprechen 365 kontinuierlichen Tagen zu fünf Minuten. Bei geändertem CandleType AnnualizationPeriods anpassen. VolatilitySymbol ist Beschriftung, VolatilitySecurity die Eingabereihe. Mechaniktests deklarieren Minuten und Faktor 252 mit BTC/TON-Proxys.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `5 min` |
| `Length` | `5` |
| `StdevMultiplier` | `7.1` |
| `VolatilitySecurity` | `null` |
| `VolatilitySymbol` | `TVC:VIX` |
| `AnnualizationPeriods` | `105120` |
