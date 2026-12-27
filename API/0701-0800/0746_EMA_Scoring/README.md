# EMA Scoring — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Three EMA pair-order comparisons and three EMA slopes contribute signed votes, yielding a score from −6 to +6. Crossing up through +4 or down through −4 enters/reverses the full target.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
E1=EMA(C,EmaLength1); E2=EMA(C,EmaLength2); E3=EMA(C,EmaLength3)
score = sign(E1-E2)+sign(E1-E3)+sign(E2-E3)
      +sign(E1-priorE1)+sign(E2-priorE2)+sign(E3-priorE3)
long = crosses score upward through ScoreThreshold
short = crosses score downward through -ScoreThreshold
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength1` | `21` |
| `EmaLength2` | `50` |
| `EmaLength3` | `100` |
| `ScoreThreshold` | `4` |
