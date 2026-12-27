# Color Gradient Framework Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie berechnet einen RSI-Farbverlauf von Rot zu Grün und handelt strikte RSI-Kreuzungen durch 50. GradientColor liefert den aktuellen ARGB-Wert; CalculateGradient bildet RSI in [0,100] ab.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
RSI = Wilder_RSI(close, RsiLength)
cross_up(RSI, 50) -> target = +Volume
cross_down(RSI, 50) -> target = -Volume
green = floor(255 * RSI / 100); red = 255 - green
GradientColor = ARGB(255, red, green, 0)
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `RsiLength` | `14` |
| `CandleType` | `00:01:00` |
