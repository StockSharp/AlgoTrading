# Buy Only EMA BB Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie kauft nur. Bandmitte ist `EMA(close, EmaLength)`, Abstand `BandDeviation × Populationsstandardabweichung(close, EmaLength)`, einschließlich aktueller Kerze. Flach und ungesperrt eröffnet Schluss strikt über EMA bei Streuung ungleich null `Volume` Long. Das Signal-Unterband bleibt Anfangsstopp. Gewinnziel ist tatsächlicher mittlerer Einstieg plus `RewardRiskRatio × max(0, tatsächlicher Einstieg − Anfangsstopp)`.

Jede spätere fertige Kerze prüft zuerst Low gegen bisherigen Stopp, dann High gegen festes Ziel; bei gleichzeitiger Berührung gewinnt der Stopp. Schluss strikt über Oberband aktiviert EMA-Nachziehen nach diesen Prüfungen; der Stopp kann nur steigen. Gewinnausstieg sperrt Einstiege bis zu einem späteren Schluss strikt unter EMA; Stoppausstieg sperrt nicht. Marktausstiege schließen nach Kerzenende vollständig, ohne Intrabar-Schutzorders.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
