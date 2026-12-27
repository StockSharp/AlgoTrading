# Ema Grid Martingale Cooldown — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Two simultaneous fast/slow EMA up-crosses start a long grid. Price steps below the last actual buy fill add bounded levels, optionally with martingale sizing. The full grid closes above its actual weighted average plus the exit buffer; cooldown gates the next grid.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
start = flat && simultaneous up-crosses of EMA pairs && barsSinceGridClose>CooldownBars
add = levels<MaxLevels && C<=lastActualBuy-GridStepPips*pip
pip = PipSize>0 ? PipSize : PriceStep
quantity = Volume*(IsMartingaleEnabled ? MartingaleMultiplier^levels : 1), bounded by MaxVolume and VolumeStep
exit = C>=actualWeightedAverage+ExitBufferPips*pip
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength1` | `9` |
| `SlowEmaLength1` | `21` |
| `FastEmaLength2` | `20` |
| `SlowEmaLength2` | `50` |
| `GridStepPips` | `100` |
| `PipSize` | `0` |
| `IsMartingaleEnabled` | `false` |
| `MartingaleMultiplier` | `2` |
| `MaxLevels` | `5` |
| `CooldownBars` | `10` |
| `ExitBufferPips` | `20` |
