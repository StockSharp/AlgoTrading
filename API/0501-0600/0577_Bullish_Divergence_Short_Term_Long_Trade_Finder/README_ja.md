# Bullish Divergence Short-Term Long Trade Finder
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

価格と RSI のダイバージェンスでロングだけを取ります。Wilder RSI は基本周期の確定終値と完全な UTC 時間足で計算します。基本周期は一時間を割り切る必要があります。基本足が欠けた時間はフィルターを更新せず、未確定時間足の RSI は使いません。

厳密な安値ピボットには左側 `PivotLeft` 本が必要で、右側 `PivotRight` 本の後に確認します。強気の乖離には、より低い価格安値、より高いピボット RSI、間隔 `[MinPivotBars, MaxPivotBars]`、`RsiBullConditionMin` 未満のピボット RSI、`RsiHourEntryThreshold` 未満の時間足 RSI、前回ピボット安値を下回る確認終値が必要です。建玉がない場合だけ `Volume` を買います。

基本 RSI が `SellWhenRsi` を超えるか、同じ間隔範囲で価格が高値更新し RSI が低下したピボットを確認すると、実際のロングを全量決済します。`StartProtection` は実際の入場約定から `StopLossPercent` 下落したときにも成行決済を出し、ゼロなら停止します。判定は確認時点の情報だけを使い、注文を過去の極値時刻へ戻しません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
