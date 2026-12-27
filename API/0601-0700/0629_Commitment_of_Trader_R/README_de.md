# Commitment of Trader R Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie verwendet den Williams %R Indikator zur Erkennung von überkauften und überverkauften Bedingungen. Ein einfacher gleitender Durchschnitt dient als optionaler Trendfilter.

Ein Long-Trade wird eröffnet, wenn Williams %R über den oberen Schwellenwert steigt und der Schlusskurs über der SMA liegt. Ein Short-Trade wird eröffnet, wenn Williams %R unter den unteren Schwellenwert fällt und der Preis unter der SMA liegt. Positionen werden geschlossen, wenn der Oszillator die Signalzone verlässt.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
high = highest_high(WilliamsPeriod); low = lowest_low(WilliamsPeriod)
R = -100 * (high - close) / (high - low)
flat_range -> no_signal
held_long && R < UpperThreshold -> target = 0
held_short && R > LowerThreshold -> target = 0
otherwise R > UpperThreshold && (!SmaEnabled || close > SMA(close, SmaLength)) -> target = +Volume
otherwise R < LowerThreshold && (!SmaEnabled || close < SMA(close, SmaLength)) -> target = -Volume
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `WilliamsPeriod` | `252` |
| `UpperThreshold` | `-10` |
| `LowerThreshold` | `-90` |
| `SmaEnabled` | `true` |
| `SmaLength` | `200` |
| `CandleType` | `1.00:00:00` |
