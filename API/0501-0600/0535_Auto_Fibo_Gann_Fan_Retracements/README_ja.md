# 自動FibonacciおよびGannファン・リトレースメント組み合わせ

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この分析戦略は注文せず、FibonacciLevels と GannLevels を公開してログへ出力します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
orders := 0
swing_high/low := newest_observed_rolling_extreme(ChannelLength)
FibonacciLevels := last_swing-swing_range*{0,0.236,0.382,0.5,0.618,0.786,1}
slope := swing_range/observed_bars_between_swings
GannLevels := last_swing+slope*{1/8,1/4,1/3,1/2,1,2,3,4,8}*(elapsed_bars+1)
outputs := public_readonly_levels + log
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| ChannelLength | 20 |

## ソースコード

- [C#](CS/AutoFiboGannFanRetracementsStrategy.cs)
- [Python](PY/auto_fibo_gann_fan_retracements_strategy.py)
