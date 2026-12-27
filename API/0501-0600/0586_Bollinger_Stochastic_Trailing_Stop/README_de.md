# Bollinger and Stochastic Trailing Stop Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der Einstieg kombiniert Bollinger-Bänder einschließlich aktueller Kerze (`SMA(close) ± BollingerMultiplier × Populationsstandardabweichung`) mit Stochastik %K. Der Rohwert ist `100 × (close − tiefstes Low) / (höchstes High − tiefstes Low)` über `StochasticLength`; bei flacher Spanne gilt 50. Das Signal ist seine SMA über `StochasticSmoothing`. Bei flacher Position eröffnet Schluss unter Unterband und %K unter `Oversold` Long; über Oberband und %K über `Overbought` Short.

Der erste Trailing-Stopp liegt beim tatsächlich ausgeführten mittleren Einstieg minus/plus dem beim Einstieg erfassten `AtrMultiplier × WilderATR(AtrLength)`. Jede spätere abgeschlossene Kerze prüft zuerst ihren Schluss gegen den bisherigen Stopp. Danach können der beste Schluss seit Einstieg und der aktuelle ATR den Stopp nur enger setzen. Der Marktausstieg schließt nach Kerzenende die volle tatsächliche Position. Es gibt weder Intrabar-Stoppausführung noch direkte Positionsumkehr.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
