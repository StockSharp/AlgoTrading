# Buying Selling Volume Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Kauf- und Verkaufsvolumen sind OHLC-Schätzungen: `buy = volume × (close − low) / (high − low)`, `sell = volume − buy`; bei Spanne null je die Hälfte. Druck ist `abs(buy − sell)`. Die Grenze ist dessen SMA über `Length` plus `StdDev` Populationsstandardabweichungen einschließlich aktuellem Wert. Wochen-VWAP gewichtet `(high + low + close) / 3` nach Volumen und beginnt montags 00:00 UTC neu. Druck strikt darüber, Kaufdominanz und Schluss über VWAP setzen `+Volume`; Verkaufsdominanz und Schluss darunter setzen `−Volume`, auch als vollständige Umkehr.

Wilder-ATR wird beim Einstieg eingefroren; Preisniveaus beruhen auf dem tatsächlichen mittleren Fill. `ProfitTargetLong`, `StopLossLong`, `ProfitTargetShort`, `StopLossShort` sind ATR-Prozente: 100 bedeutet einen ATR, nicht 100% des Preises. Spätere fertige Kerzen prüfen High/Low; bei beidseitiger Berührung hat der Stopp Vorrang. Danach schließt eine Marketorder die volle Position. Dies sind OHLC-Schätzungen und Kerzenausstiege, keine Aggressor-Handelsdaten oder Intrabar-Schutzorders.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
