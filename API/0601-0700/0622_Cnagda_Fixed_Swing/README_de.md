# Cnagda Fixed Swing Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Eine Strategie, die Heikin-Ashi-Kerzen mit zwei Modi verwendet:
- **RSI**: Einstiege, wenn der kurze EMA des RSI den langen EMA bei hohem Volumen kreuzt.
- **Scalp**: Einstiege basierend auf EMA- und WMA-Kreuzungen des Heikin-Ashi-Schlusskurses.

Der Stop Loss wird beim letzten Swing-Hoch oder -Tief gesetzt und der Take Profit verwendet ein festes Risiko/Rendite-Vielfaches.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HA_close = (open + high + low + close) / 4
input = Wilder_RSI(HA_close, RsiLength) if IsRsiMode else HA_close
fast = EMA(input, FastLength)
slow = EMA(input, SlowLength) if IsRsiMode else WMA(input, SlowLength)
side = +1 if cross_up(fast, slow) else -1 if cross_down(fast, slow) else 0
flat && side != 0 && (!IsRsiMode || volume > SMA(volume, VolumeLength)) -> target = side * Volume
stop = lowest_raw_low(SwingLookback) for long; highest_raw_high(SwingLookback) for short
profit = actual_average_entry + side * RiskReward * max(0, side * (actual_average_entry - stop))
held -> exit_on_subsequent_high_low_stop_or_profit
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Schutzniveaus basieren auf tatsächlichen Einstiegsausführungen. High/Low späterer fertiger Kerzen prüfen die Niveaus und lösen nach Kerzenende einen vollständigen Marktausstieg aus; bei beidseitiger Berührung hat der Stopp Vorrang.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `IsRsiMode` | `true` |
| `SwingLookback` | `10` |
| `RiskReward` | `2` |
| `RsiLength` | `14` |
| `FastLength` | `5` |
| `SlowLength` | `20` |
| `VolumeLength` | `20` |
| `CandleType` | `00:01:00` |
