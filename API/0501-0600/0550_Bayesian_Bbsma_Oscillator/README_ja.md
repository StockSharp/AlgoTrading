# ベイジアン BBSMA オシレーター戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、Bollinger BandsとSMAを基にしたベイジアンモデルを使って、次のローソク足が上または下にブレイクする確率を推定します。Bill WilliamsのAcceleratorとAlligatorインジケーターによるオプションの確認でシグナルをフィルタリングできます。上方ブレイクの確率が閾値を超えると、ロングトレードが開かれます。下方ブレイクの高い確率はショートを引き起こします。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
levels := {BB.upper,BB.middle,SMA}
p_i := count(C>level_i)/(count(C>level_i)+count(C<level_i)), over BayesPeriod
sigma_up := product(p_i)/(product(p_i)+product(1-p_i)); sigma_down := inverse_odds
prime := sigma_up*sigma_down/(sigma_up*sigma_down+(1-sigma_up)*(1-sigma_down))
threshold := LowerThreshold/100
L/S := cross_up(sigma_up/down,threshold) || (cross_up(prime,threshold) && matching_probability_dominates)
IsBwConfirmationEnabled => matching_AO_AC_direction && O,C beyond shifted_SMMA_jaw
opposite_signal => reverse_full_position
undefined_denominator => no_signal
stop_loss := none; take_profit := none
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 5 min |
| BbSmaPeriod | 20 |
| BbStdDevMult | 2.5 |
| AoFast | 5 |
| AoSlow | 34 |
| AcFast | 5 |
| SmaPeriod | 20 |
| BayesPeriod | 20 |
| LowerThreshold | 15 |
| JawLength | 13 |
| IsBwConfirmationEnabled | false |

## ソースコード

- [C#](CS/BayesianBbsmaOscillatorStrategy.cs)
- [Python](PY/bayesian_bbsma_oscillator_strategy.py)
