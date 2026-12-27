# Dual Momentum — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Hold the risky asset when its Period-return is positive and exceeds the explicit safe asset's return; otherwise hold the safe asset. Sell the actually filled old leg completely before buying the new leg on a subsequent synchronized observation. Both legs remain long only.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
riskyMomentum = riskyClose/riskyClose[Period]-1
safeMomentum = safeClose/safeClose[Period]-1
chooseRisky = riskyMomentum>0 && riskyMomentum>safeMomentum
rotation = sell entire old actual long; wait for completion; buy selected asset on next joined observation
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

External inputs must be supplied explicitly as distinct securities publishing the stated series in the stated units. Missing observations do not advance a joined signal. The BTC/TON mechanics fixtures do not provide real VIX, EPU, dominance or earnings history.

Published defaults are preserved. The packaged 2024 month cannot satisfy the 2025-only calendar or 12×30-day / 200-week warmups. Dedicated checks verify these limits and use explicitly declared shorter-frame or calendar-mapped mechanics profiles.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `30 d` |
| `Period` | `12` |
| `SafeSecurity` | `null` |
