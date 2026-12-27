# Bollinger EMA Stats Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Zwei Bollinger-Sätze teilen SMA und Populationsabweichung über `BollingerLength` Schlusskurse einschließlich des aktuellen. Ohne Position wird unter `mean − EntryMultiplier × sd` gekauft oder über `mean + EntryMultiplier × sd` verkauft. `StopMultiplier` muss größer als der Einstiegsfaktor sein. Ein Schluss bereits jenseits des äußeren Stopps verhindert den Einstieg.

Der passende äußere Stopp wird beim Einstiegssignal fixiert. Bei späteren abgeschlossenen Kerzen schließt Long vollständig, wenn das Tief den Stopp oder der Schluss die aktuelle `EmaPeriod`-EMA erreicht; Short verwendet Hoch und umgekehrte EMA-Ungleichung. Spätere Bänder weiten den Stopp nicht aus. Extreme werden nach Kerzenabschluss geprüft, danach erfolgt ein Marktausstieg; das EMA-Ziel folgt abgeschlossenen Kursen.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
