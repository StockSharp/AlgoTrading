# Klassische nackte Z-Score-Arbitrage-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie handelt die Spread zwischen zwei Assets mittels Z-Score. Wenn der Z-Score des Spreads über einen positiven Schwellenwert steigt, verkauft die Strategie das erste Asset und kauft das zweite. Wenn der Z-Score unter den negativen Schwellenwert fällt, kauft sie das erste Asset und verkauft das zweite. Positionen werden geschlossen, wenn der Z-Score gegen null revertiert.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
require SecondSecurity != null && SecondSecurity.Id != Security.Id
sample = primary_close - secondary_close
accept_only_finished_samples_with_identical_UTC_open_times
z = (sample - SMA(sample, LookbackPeriod)) / population_STD(sample, LookbackPeriod)
population_STD == 0 -> z = 0
flat && z > ZScoreThreshold -> targets = (-Volume, +Volume)
flat && z < -ZScoreThreshold -> targets = (+Volume, -Volume)
long_primary && z >= 0 -> targets = (0, 0)
short_primary && z <= 0 -> targets = (0, 0)
each_leg_order = target[leg] - actual_own_filled_position[leg]
wait_until_both_previous_orders_finish
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `LookbackPeriod` | `20` |
| `ZScoreThreshold` | `2` |
| `SecondSecurity` | `null` |
| `CandleType` | `00:01:00` |
