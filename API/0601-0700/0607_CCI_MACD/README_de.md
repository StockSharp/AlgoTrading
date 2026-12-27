# CCI MACD-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Kombiniert CCI-Kreuzungen mit einem MACD-Filter und EMA/ATR-Bändern, um in Trendrichtung zu handeln.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
CCI = typical_price_CCI(CciLength)
MACD = EMA(close, MacdFast) - EMA(close, MacdSlow)
fast = EMA(close, EmaFastLength); slow = EMA(close, EmaSlowLength)
ATR = Wilder_ATR(AtrLength)
cross_up(CCI, 0) && MACD > 0 && close > fast && close > slow && close < fast + AtrMultiplier * ATR -> target = +Volume
cross_down(CCI, 0) && MACD < 0 && close < fast && close < slow && close > fast - AtrMultiplier * ATR -> target = -Volume
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CciLength` | `20` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `EmaFastLength` | `125` |
| `EmaSlowLength` | `750` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `2` |
| `CandleType` | `00:01:00` |
