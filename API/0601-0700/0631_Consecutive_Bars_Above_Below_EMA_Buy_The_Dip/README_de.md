# Aufeinanderfolgende Balken Ober-/Unterhalb EMA Dip-Kauf-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie kauft nach mehreren aufeinanderfolgenden Schlusskursen unterhalb eines gleitenden Durchschnitts und steigt aus, wenn der Kurs über das Hoch der vorherigen Kerze schließt.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
average = EMA(close, AverageLength) if IsEma else SMA(close, AverageLength)
below_count = below_count + 1 if close < average else 0
flat && below_count >= ConsecutiveBars -> target = +Volume
long && close > previous_high -> target = 0
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `AverageLength` | `20` |
| `ConsecutiveBars` | `3` |
| `IsEma` | `true` |
| `CandleType` | `00:01:00` |
