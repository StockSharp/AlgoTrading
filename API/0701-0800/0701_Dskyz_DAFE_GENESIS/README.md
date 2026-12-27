# Dskyz DAFE GENESIS — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long needs SMA9>SMA30, RSI9>55 and EMA8>EMA21; short needs all mirrored conditions with RSI9<45. An opposite EMA alignment first flattens the position.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
long = SMA(C,9)>SMA(C,30) && RSI(C,9)>55 && EMA(C,8)>EMA(C,21)
short = SMA(C,9)<SMA(C,30) && RSI(C,9)<45 && EMA(C,8)<EMA(C,21)
exitLong = EMA(C,8)<EMA(C,21); exitShort = EMA(C,8)>EMA(C,21)
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `FastSmaLength` | `9` |
| `SlowSmaLength` | `30` |
| `RsiLength` | `9` |
| `LongRsi` | `55` |
| `ShortRsi` | `45` |
| `FastEmaLength` | `8` |
| `SlowEmaLength` | `21` |
