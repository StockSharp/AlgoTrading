# Bitcoin CME–Spot Spread
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt die Futures-Seite des Spreads CME Bitcoin / Bitfinex BTCUSD. `Security` bezeichnet den Future, `SpotSecurity` ein anderes Kassainstrument mit derselben Kurswährung. Beide Datenströme müssen abgeschlossene Kerzen desselben Intervalls liefern. Nur identische UTC-Eröffnungszeiten bilden ein Paar; fehlende Werte werden nicht durch alte Kurse ersetzt.

Der Spread ist `F − S`. Bollinger-Bänder verwenden Mittelwert und Populationsstandardabweichung der **vorherigen** `Length` Paare ohne das aktuelle Paar. Ohne Position kauft die Strategie `Volume` unter dem unteren Band oder verkauft darüber am oberen Band. Vor vollständigem Fenster und bei Standardabweichung null erfolgt kein Einstieg.

Vier kumulative Gewinnziele liegen `1, 2, 3, 4 × TakeProfitStepPercent` Prozent vom gewichteten tatsächlichen Einstiegskurs entfernt und schließen jeweils ein Viertel der anfänglich ausgeführten Menge. Restmengen werden auf den Mengenschritt abgerundet; kleine Positionen können dadurch Stufen zusammenfassen. `MaxHoldBars` zählt passende Paare nach der ersten Einstiegsausführung und schließt unabhängig von neuen Bandsignalen den gesamten Rest. Ausstiege verwenden abgeschlossene Schlusskurse; das Kassainstrument wird nur beobachtet.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |
