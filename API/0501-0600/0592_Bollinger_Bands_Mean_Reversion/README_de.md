# Bollinger Bands Mean Reversion Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie kauft Rücksetzer zur Mittelwertrückkehr und hält ausschließlich Long. Bollinger-Bänder sind `SMA(close, BollingerLength) ± BollingerMultiplier × Populationsstandardabweichung(close, BollingerLength)` einschließlich aktueller Kerze. Nach Fensterbildung eröffnet Schluss strikt unter Unterband aus flacher Position `Volume` Long.

Schluss strikt über Oberband schließt die volle tatsächlich ausgeführte Longposition. Gleichheit an einem Band löst kein Signal aus. Kein EMA-Kreuz, Short-Einstieg, Mittelband-Ausstieg oder Schutzstopp. Alle Ein- und Ausstiege erfolgen per Marketorder nach Kerzenende.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
