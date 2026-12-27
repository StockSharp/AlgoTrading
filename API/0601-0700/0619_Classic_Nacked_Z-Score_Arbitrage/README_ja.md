# クラシック・ネイキッドZ-Score裁定戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略はZ-Scoreを使用して2つの資産間のスプレッドを取引します。スプレッドのz-scoreがプラスの閾値を上回ると、戦略は第1の資産を売り、第2の資産を買います。z-scoreがマイナスの閾値を下回ると、第1の資産を買い、第2の資産を売ります。z-scoreがゼロに向かって戻るとポジションを決済します。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
require SecondSecurity != null && SecondSecurity.Id != Security.Id
sample = primary_close - secondary_close
accept_only_finished_samples_with_identical_UTC_open_times
z = (sample - SMA(sample, LookbackPeriod)) / population_STD(sample, LookbackPeriod)
population_STD == 0 -> z = 0
flat && z > ZScoreThreshold -> targets = (-Volume, +Volume)
flat && z < -ZScoreThreshold -> targets = (+Volume, -Volume)
long_primary && z >= 0 -> targets = (0, 0)
short_primary && z <= 0 -> targets = (0, 0)
each_leg_order = target[leg] - actual_own_filled_position[leg]
wait_until_both_previous_orders_finish
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `LookbackPeriod` | `20` |
| `ZScoreThreshold` | `2` |
| `SecondSecurity` | `null` |
| `CandleType` | `00:01:00` |
