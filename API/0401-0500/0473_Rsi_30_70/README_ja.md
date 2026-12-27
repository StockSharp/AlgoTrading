# RSI 30-70 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

このシンプルなモメンタム戦略は、相対力指数（RSI）を使って売られすぎおよび買われすぎゾーンを特定します。RSI が売られすぎのレベルを下回るとロングポジションを建てます。RSI が買われすぎの閾値を上回るとトレードを決済します。このシステムは単一の時間軸で動作し、ショートトレードは行いません。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := RSI(RsiLength)<RsiOversold
S := false
X_L := RSI(RsiLength)>RsiOverbought
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| RsiLength | 14 |
| RsiOverbought | 70 |
| RsiOversold | 30 |
| CooldownBars | 10 |

## ソースコード

- [C#](CS/Rsi3070Strategy.cs)
- [Python](PY/rsi_30_70_strategy.py)
