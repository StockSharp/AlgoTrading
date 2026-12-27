# BullBear Volume Percentile TP
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Bull/Bear パワーは `high + low − 2 × EMA(close)` です。EMA 確定後、現在値を含む `ZLength` 個の平均と母標準偏差で Z スコアを求めます。`ZThreshold` の厳密な上抜けで `+Volume`、`−ZThreshold` の下抜けで `−Volume` を目標にします。反対の入場シグナルは実際の約定建玉を全て反転します。ロングはゼロの下抜け、ショートは上抜けで決済します。

価格と出来高のパーセンタイルは現在値を含む順位 `count(value ≤ current) / PercentileLength` です。入場時に `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)` を固定します。ロングでは `priceFactor = 1 − priceRank`、ショートでは `priceRank` です。三つの距離 `ATR × factor × Target1/2/3` も固定し、実際の約定加重平均価格から目標を計算します。

各目標で初回数量の三分の一ずつを累積決済し、三段目で全量を閉じます。残量は数量刻みで切り捨てます。全ての計算窓が揃うまで入場せず、パワーの標準偏差がゼロ、または出来高が無効な場合も新規入場しません。既存の利確は新たな交差がなくても有効です。判定は確定足の終値で行い、独立したストップロスはありません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `EmaLength` | `21` |
| `ZLength` | `252` |
| `ZThreshold` | `1.618` |
| `AtrLength` | `20` |
| `VolumeLength` | `100` |
| `PercentileLength` | `100` |
| `Target1` | `1.618` |
| `Target2` | `2.382` |
| `Target3` | `3.618` |
| `CandleType` | `00:01:00` |
