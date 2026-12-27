# 調整可能なMAと交互極値戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略はボリンジャーバンドを使用して、交互の極値を持つ調整可能な移動平均を模倣します。価格が上部バンドを上抜けたときにロングポジションを開き、価格が下部バンドを下抜けたときにショートポジションを開きます。行き過ぎ状態が交互に切り替わり、同方向での連続取引を防ぎます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := cross_up(H,BB.upper) && last_signal!=L
S := !L && cross_down(L,BB.lower) && last_signal!=S
last_signal := alternating_signal_state
opposite_signal => reverse_full_position
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| Length | 50 |
| Multiplier | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |

## ソースコード

- [C#](CS/AdjustableMaAlternatingExtremitiesStrategy.cs)
- [Python](PY/adjustable_ma_alternating_extremities_strategy.py)
