# DCA-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie kauft in regelmäßigen Abständen einen festen Quotierungswährungsbetrag, entweder an einem gewählten Wochentag oder nach einer festgelegten Anzahl von Kerzen. Optional werden alle Positionen nach einem angegebenen Enddatum geschlossen.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Das Budget setzt eine Notierung in derselben Währung voraus. Mengen werden auf den Volumenschritt abgerundet und gegen Instrumentgrenzen geprüft. Marktausführungen können den tatsächlichen Betrag ändern. Ein kurzes Archiv oder unerreichbares Gewinnziel belegt keine Standardausstiege.

```text
dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
UseDayOfWeek=false: buy after every EveryXCandles eligible online finished candles
UseDayOfWeek=true: buy at most once on each selected UTC weekday date
quantity = floor(min(CapitalToInvest/Close,MaxVolume)/VolumeStep)*VolumeStep
skip quantities below MinVolume; decimal arithmetic preserves exact step multiples
each order adds to the actual held long; no shorts or EMA signal
at/after EndDate stop buying
CloseAllOnLastCandle=true liquidates the actual remaining long once at/after EndDate
false leaves the accumulated holding; no forced test-end liquidation
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `5 Minutes` |
| `CapitalToInvest` | `200` |
| `StartDate` | `DateTime.MinValue` |
| `EndDate` | `DateTime.MaxValue` |
| `CloseAllOnLastCandle` | `false` |
| `UseDayOfWeek` | `false` |
| `DayOfWeek` | `DayOfWeek.Wednesday` |
| `EveryXCandles` | `72` |
