# Bitcoin Futures–Spot Tri-Frame
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

同じ建値通貨の別の `SpotSecurity` に対する生の価格差 `F − S` で先物を売買します。`Security` に先物を指定し、両方の確定足を供給します。UTC の開始時刻は完全一致が必要で、欠損価格を持ち越しません。

三つの時間足ごとに、最新の確定スプレッドを含む `Length` 個から平均と母標準偏差を計算します。第2、第3周期は順に長くし、基本周期の整数倍にします。上位足は全ての基本ペアと最後の境界が揃って初めて確定します。確定の間は直前の確定 Z スコアを保持し、未確定足はシグナルを出しません。

全てのスコアが `ZThreshold` より大きければ目標は `+Volume`、全てが `−ZThreshold` より小さければ `−Volume` です。それ以外では新しい方向を選びません。反転時は実際の約定建玉との差を全量発注します。`HoldDays` は最初の入場約定から暦日で数え、残量を決済します。任意のネイティブ保護 `TakeProfitPercent`、`StopLossPercent` は実際の先物約定を基準にし、ゼロなら各保護を無効にします。

現物の配信が止まっても、確定先物足で保有期限を確認します。決済した足では再入場せず、ネイティブ保護の決済は成行注文を使います。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
