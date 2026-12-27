# Bjorgum Double Tap
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

確認済みのダブルボトムとダブルトップを売買します。厳密なピボットには左右それぞれ `PivotLength` 本の確定足が必要です。安値–高値–安値、または高値–安値–高値という交互の三点だけを使い、同種のピボットが続く場合はより極端なものを残します。

中央ピボットがネックラインです。外縁は二つの安値の低い方、または高値の高い方で、高さは外縁からネックラインまでの距離です。二つの底や頂点の差は高さの `PivotTolerancePercent` パーセント以下とします。確認後の確定終値がネックラインを底では厳密に上抜け、頂点では下抜けしたときだけ入場します。一つの確認形態につき一回、建玉なしから `±Volume` を目標にします。

ロングを `direction = +1`、ショートを `−1` として `stop = edge + direction × height × StopLossFib / 100`、`target = neckline + direction × height × TargetFib / 100` を固定します。ストップ戻し率ゼロでは外縁に置きます。入場終値が既に目標やストップを越えていれば見送ります。確定終値がいずれかに達すると実際の全残量を決済します。足内注文ではなく、固定水準の終値判定です。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
