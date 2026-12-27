# CCI + EMA-Strategie mit prozentualem oder ATR TP/SL

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie kombiniert den Commodity Channel Index (CCI) mit einem optionalen EMA-Trendfilter und RSI-Bestätigung.
Positionen werden eröffnet, wenn der CCI extreme Zonen verlässt und optionale Filter den Handel zulassen.
Take-Profit und Stop-Loss können entweder als Prozentsätze des Einstiegspreises oder mithilfe von ATR-basierten Niveaus mit einem Risiko-Ertrags-Verhältnis berechnet werden.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
TP = (high + low + close) / 3
CCI = (TP - SMA(TP, CciLength)) / (0.015 * mean_absolute_deviation(TP, CciLength))
EMA = EMA(close, EmaLength); Wilder_RSI = Wilder_RSI(close, RsiLength)
signal_Wilder_ATR = Wilder_ATR(AtrLength)
long = cross_up(CCI, Oversold) && (!IsEmaFilterEnabled || close > EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI < RsiOversold)
short = cross_down(CCI, Overbought) && (!IsEmaFilterEnabled || close < EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI > RsiOverbought)
flat && (long || short) -> target = side * Volume
distance = signal_Wilder_ATR * AtrMultiplier if IsAtrRisk else actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
held -> exit_on_subsequent_high_low_stop_or_profit
held_long && cross_up(CCI, Overbought) -> target = 0
held_short && cross_down(CCI, Oversold) -> target = 0
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Schutzniveaus basieren auf tatsächlichen Einstiegsausführungen. High/Low späterer fertiger Kerzen prüfen die Niveaus und lösen nach Kerzenende einen vollständigen Marktausstieg aus; bei beidseitiger Berührung hat der Stopp Vorrang.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CciLength` | `20` |
| `Oversold` | `-100` |
| `Overbought` | `100` |
| `IsEmaFilterEnabled` | `true` |
| `EmaLength` | `200` |
| `IsRsiFilterEnabled` | `false` |
| `RsiLength` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `IsAtrRisk` | `true` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `CandleType` | `00:01:00` |
