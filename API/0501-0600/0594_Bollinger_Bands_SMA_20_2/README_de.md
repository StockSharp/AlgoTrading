# Bollinger Bands SMA 20-2 Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie verwendet Bollinger Bands, die auf einem einfachen gleitenden Durchschnitt über 20 Perioden mit einem Multiplikator von 2 Standardabweichungen basieren. Sie geht long, wenn der Preis über das untere Band kreuzt, und short, wenn der Preis unter das obere Band kreuzt. Positionen werden bei entgegengesetzten Signalen umgekehrt, ohne explizite Stop Losses.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
mean = SMA(close, BollingerLength)
sd = population_STD(close, BollingerLength)
lower = mean - BollingerMultiplier * sd
upper = mean + BollingerMultiplier * sd
cross_up(close, lower) -> target = +Volume
cross_down(close, upper) -> target = -Volume
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
