# DCA Dual Trailing Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy enters long on a fast EMA crossing above a slow EMA. Up to two safety orders are placed when price falls by ATR-based or percentage thresholds. Positions are protected by a standard trailing stop and a secondary lock-in trailing stop enabled after a profit threshold.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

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

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

USD budgets assume a USD/USDT quoted instrument. Quantity uses the signal close and is rounded down to the volume step within instrument bounds; actual notional depends on market fills. A completed close checks the previous trailing stop before tightening it.

## Parameters and defaults

| Parameter | Default |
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
