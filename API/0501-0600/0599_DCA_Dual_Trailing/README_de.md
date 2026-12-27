# DCA Doppel-Trailing-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie geht long, wenn ein schneller EMA über einen langsamen EMA kreuzt. Bis zu zwei Sicherheitsorders werden platziert, wenn der Preis um ATR-basierte oder prozentuale Schwellenwerte fällt. Positionen sind durch einen Standard-Trailing Stop und einen sekundären Lock-in-Trailing Stop geschützt, der nach einem Gewinnschwellenwert aktiviert wird.

## Berechnungs- und Ausführungsregeln

Fenster schließen die aktuelle fertige Kerze ein. Die Standardabweichung ist die Populationsabweichung; genannte ATR und RSI nutzen Wilder-Glättung. Kreuzungen vergleichen Vor- und aktuelle Werte beider Reihen.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
fast = EMA(close, FastEmaPeriod); slow = EMA(close, SlowEmaPeriod)
flat && cross_up(fast, slow) && (!IsDateFilterEnabled || UTC_time >= StartTime) -> base_order
quantity = floor(USD_budget / signal_close / VolumeStep) * VolumeStep
quantity = min(quantity, floor(MaxVolume / VolumeStep) * VolumeStep) if MaxVolume is configured
quantity < (MinVolume if configured else VolumeStep) -> no_order
anchor = actual_average_base_entry
entry_Wilder_ATR = signal_Wilder_ATR(AtrLength)
initial_stop = actual_average_base_entry * (1 - TrailingStopPercent / 100)
safety_distance[k] = entry_Wilder_ATR * AtrSo[k]Multiplier
    if IsAtrSpacing else anchor * So[k]Percent / 100
held && (close <= previous_stop || cross_down(fast, slow)) -> close_and_return
best = max(best, close)
lock = lock || close >= actual_average_position_entry * (1 + LockInTriggerPercent / 100)
next_stop = max(previous_stop, best * (1 - TrailingStopPercent / 100),
    best * (1 - LockInTrailPercent / 100) if lock)
held && stage < 2 && bars_since_last_fill >= CooldownBars && close <= anchor - safety_distance[next] -> add_once
```

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

USD-Budgets setzen eine USD/USDT-Notierung voraus. Die Menge nutzt den Signalschluss und wird innerhalb der Instrumentgrenzen auf den Volumenschritt abgerundet; der tatsächliche Betrag hängt von Marktausführungen ab. Der fertige Schluss prüft den bisherigen Trailing-Stopp vor dem Nachziehen.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `FastEmaPeriod` | `12` |
| `SlowEmaPeriod` | `26` |
| `IsDateFilterEnabled` | `false` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `IsAtrSpacing` | `true` |
| `AtrLength` | `14` |
| `AtrSo1Multiplier` | `1` |
| `AtrSo2Multiplier` | `2` |
| `So1Percent` | `1` |
| `So2Percent` | `2` |
| `CooldownBars` | `1` |
| `BaseOrderUsd` | `1000` |
| `SafetyOrder1Usd` | `1000` |
| `SafetyOrder2Usd` | `2000` |
| `TrailingStopPercent` | `2` |
| `LockInTriggerPercent` | `1` |
| `LockInTrailPercent` | `0.5` |
| `CandleType` | `00:01:00` |
