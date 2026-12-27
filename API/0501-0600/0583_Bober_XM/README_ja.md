# Bober XM Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Keltner 中心は `EMA(close, EmaPeriod)`、境界は `center ± KeltnerMultiplier × WilderATR(AtrPeriod)` です。二段階の Wilder ADX を含む全窓の準備が必要です。ADX が `AdxThreshold` を厳密に超え、終値が上限と `WMA(WmaPeriod)` の両方より上なら `+Volume`、下限と WMA の両方より下なら `−Volume` を目標にします。

OBV は終値上昇時に出来高を加算、下落時に減算し、同値なら維持します。`ObvMaPeriod` の SMA は現在値を含みます。ADX が閾値を超えている間、OBV が平均未満ならロング、平均超ならショートを全決済します。退出は新方向より優先します。ネイティブ `StopLossPercent` は実際の入場約定を基準に成行退出し、ゼロなら無効です。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |
