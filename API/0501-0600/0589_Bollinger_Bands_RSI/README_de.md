# Bollinger Bands + RSI Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Nur Long: Bollinger-Bänder einschließlich aktueller Kerze (`SMA(close, BollingerLength) ± BollingerMultiplier × Populationsstandardabweichung`) werden mit Wilder-RSI über `RsiLength` kombiniert. Ohne Position eröffnet Schluss strikt unter Unterband und RSI strikt unter `Oversold` `Volume` Long.

Die volle Position schließt bei RSI-Aufwärtskreuz durch `RsiExitLevel` (vorher höchstens auf, aktuell strikt über dem Niveau), oder Schluss strikt über Oberband und RSI strikt über `Overbought`. Keine Short-Einstiege und kein Schutzstopp. Zuvor unbestimmte RSI-Schwellen sind ausdrücklich 30/70, Ausstiegsniveau 50; alle einstellbar. Signale lösen nach Kerzenende Marketorders aus.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
