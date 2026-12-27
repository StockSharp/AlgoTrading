# Bollinger-Ausbruch-Richtung

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt Bollinger-Bands-Ausbrüche, gefiltert durch RSI. Richtung kann long, short oder beides sein. Verwendet feste Stop Loss und Take Profit basierend auf dem Risiko-Ertrags-Verhältnis.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
bands = SMA(close, BollingerLength) +/- BollingerMultiplier * population_STD(close, BollingerLength)
rsi = Wilder_RSI(close, RsiLength)
flat && close > upper && rsi > RsiMidline && allowed(Buy) -> target = +Volume
flat && close < lower && rsi < RsiMidline && allowed(Sell) -> target = -Volume
distance = actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
long_exit = next_low <= stop || next_high >= profit
short_exit = next_high >= stop || next_low <= profit
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Schutzniveaus basieren auf tatsächlichen Einstiegsausführungen. High/Low späterer fertiger Kerzen prüfen die Niveaus und lösen nach Kerzenende einen vollständigen Marktausstieg aus; bei beidseitiger Berührung hat der Stopp Vorrang.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `RsiMidline` | `50` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `TradeDirection` | `null` |
| `CandleType` | `00:01:00` |
