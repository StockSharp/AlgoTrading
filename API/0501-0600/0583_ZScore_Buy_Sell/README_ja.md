# ZScoreによる売買戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略はZScoreを使用して移動平均からの極端な乖離を検出します。
ZScoreが閾値を上下にクロスするとポジションが建てられ、クールダウンによって重複シグナルが防止されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
z := (C-SMA(C,RollingWindow))/population_std(C,RollingWindow)
L := z<-ZThreshold && elapsed_bars_since_long>=CoolDown
S := z>ZThreshold && elapsed_bars_since_short>=CoolDown
population_std=0 => no_signal
opposite_eligible_signal => reverse_full_position
cooldown_clocks := separate_long_and_short
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| RollingWindow | 80 |
| ZThreshold | 2.8 |
| CoolDown | 5 |

## ソースコード

- [C#](CS/ZScoreBuySellStrategy.cs)
- [Python](PY/z_score_buy_sell_strategy.py)
