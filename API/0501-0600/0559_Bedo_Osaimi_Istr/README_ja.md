# Bedo Osaimi Istr戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

終値と始値の移動平均を比較するシンプルなトレンドフォロー戦略です。終値の移動平均が始値の移動平均を上回ったときにロングポジションを開きます。逆のクロスが発生するとポジションが反転されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := cross_up(SMA(C,MaLength),SMA(O,MaLength))
S := cross_down(SMA(C,MaLength),SMA(O,MaLength))
opposite_signal => reverse_full_position
forced_initial_order := false; hidden_percentage_protection := false
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 5 min |
| MaLength | 20 |

## ソースコード

- [C#](CS/BedoOsaimiIstrStrategy.cs)
- [Python](PY/bedo_osaimi_istr_strategy.py)
