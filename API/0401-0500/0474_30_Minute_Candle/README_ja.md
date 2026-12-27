# 30分足戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

このアプローチは、現在の 30 分足の始値を前のローソク足の終値と比較します。
新しいローソク足が前の終値より高く始まった場合、ロングポジションを建てます。
すでにロングを保有している状態で次のローソク足が前の終値より低く始まった場合、戦略はショートポジションに転換します。
すべての建玉は現在のローソク足が終わる 1 分前に決済されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

公開された売り規則は既存の買い建玉を必要とします。足の終了前に予定どおり決済した後、下窓だけでゼロ建玉から新規売りは行いません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## ソースコード

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
