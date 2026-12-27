# Chandelier Exit mit 200 EMA Filter-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie verwendet ATR-basierte Chandelier Exit-Niveaus zur Bestimmung der Marktrichtung. Trades werden nur eröffnet, wenn der Preis das Richtungsniveau kreuzt und mit dem 200-Perioden-EMA-Trendfilter übereinstimmt.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
ATR = Wilder_ATR(AtrPeriod)
long_raw = highest(close if IsCloseExtremums else high, AtrPeriod) - AtrMultiplier * ATR
short_raw = lowest(close if IsCloseExtremums else low, AtrPeriod) + AtrMultiplier * ATR
long_stop = max(long_raw, previous_long_stop) if previous_close > previous_long_stop else long_raw
short_stop = min(short_raw, previous_short_stop) if previous_close < previous_short_stop else short_raw
close > previous_short_stop -> direction = +1
else close < previous_long_stop -> direction = -1
direction_flip -> target = +Volume if direction > 0 && close > EMA(close, EmaLength)
    else -Volume if direction < 0 && close < EMA(close, EmaLength) else 0
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `AtrPeriod` | `22` |
| `AtrMultiplier` | `3` |
| `IsCloseExtremums` | `true` |
| `EmaLength` | `200` |
| `CandleType` | `00:01:00` |
