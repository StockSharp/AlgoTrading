# Combo 2/20 EMA & CCI Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Kombiniert ein benutzerdefiniertes 2/20-EMA-Signal mit CCI-Trendbestätigung. Geht Long, wenn beide Indikatoren bullisch sind, Short wenn beide bärisch sind, und schließt die Position andernfalls.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
fast = EMA(close, FastEmaLength)
slow = EMA(close, SlowEmaLength)
CCI = typical_price_CCI(CciLength)
target = +Volume if fast > slow && CCI > 0
    else -Volume if fast < slow && CCI < 0 else 0
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `FastEmaLength` | `2` |
| `SlowEmaLength` | `20` |
| `CciLength` | `20` |
| `CandleType` | `00:01:00` |
