# Bollinger Bands Enhanced Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Nur Long: Ein Rücksetzer wird gekauft, wenn die gesamte Signalkerze über `EMA(EmaPeriod)` liegt: Low strikt über EMA und höchstens am unteren Bollinger-Band. Bänder sind `SMA(close, BollingerPeriod) ± BollingerMultiplier × Populationsstandardabweichung`, einschließlich aktueller Kerze.

Wilder-ATR über `AtrPeriod` wird am Einstiegssignal eingefroren. Vom tatsächlichen mittleren Fill liegt der Stopp `StopAtr × ATR` darunter, die Aktivierung `TrailAtr × ATR` darüber. Berührt Low einer späteren fertigen Kerze den Stopp, schließt die volle Position. Nach Erreichen der Aktivierung durch High können folgende Kerzen auch bei Schluss strikt unter der aktuellen Mittel-SMA aussteigen. Aktivierung gilt erst ab der nächsten Kerze, nicht rückwirkend; Stopp hat Vorrang. Beide Ausstiege sind Marketorders nach Kerzenende; die Aktivierung ist weder Gewinnorder noch ATR-Trailing-Stopp.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

