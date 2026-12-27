# Bitcoin Momentum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

確定した上位足 EMA を使うロング専用のモメンタム戦略です。上位周期は基本周期の整数倍にします。全ての基本足と終了境界が揃った UTC 区間だけを使い、七日区間は月曜日に開始します。初期設定では完全な 20 週間が必要で、一か月の履歴では初期設定の入場を検証できません。

入場には EMA、ATR、高値窓の準備完了、上位 EMA を超える基本足確定終値、両端を含む UTC 期間内の開始時刻が必要です。警戒条件は、基本足が陰線で **かつ** ATR が前回の確定値より増加した場合と定義します。警戒時は入りません。建玉がなければ目標は `+Volume` です。

初期トレールは `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier` です。保有中は先に前足の水準を確認し、その後に限り `max(previousTrail, newLevel)` で引き上げます。緩めることはありません。確定終値がトレール以下、確定上位 EMA 未満、または `EndTime` 後なら実際の建玉を全量決済します。足内のネイティブストップではなく、終値による退出です。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
