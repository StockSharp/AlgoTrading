# Three Down Three Up 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、指定した回数の連続する下降終値の後に買いを入れ、上昇終値が連続した後にポジションを閉じます。オプションの EMA フィルターを使うと、価格が移動平均を上回っているときのみエントリーが許可されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := consecutive_falling_closes>=BuyTrigger && (!IsEmaFilterEnabled || C>EMA(EmaLength))
S := false
X_L := consecutive_rising_closes>=SellTrigger
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| BuyTrigger | 3 |
| SellTrigger | 3 |
| EmaLength | 200 |
| CooldownBars | 12 |
| IsEmaFilterEnabled | true |

## ソースコード

- [C#](CS/ThreeDownThreeUpStrategy.cs)
- [Python](PY/three_down_three_up_strategy.py)
