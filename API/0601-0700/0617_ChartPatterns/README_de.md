# Chart-Muster-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie erkennt einfache aufsteigende und absteigende Kanäle basierend auf aufeinanderfolgenden Kerzenhochs und -tiefs. Sie kauft, wenn eine Kerze ein höheres Hoch und ein höheres Tief bildet, und verkauft, wenn ein niedrigeres Hoch und ein niedrigeres Tief erscheinen.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
high > previous_high && low > previous_low -> target = +Volume
high < previous_high && low < previous_low -> target = -Volume
otherwise -> hold_actual_position
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `00:01:00` |
