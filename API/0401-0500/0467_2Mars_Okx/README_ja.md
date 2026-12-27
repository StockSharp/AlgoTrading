# 2Mars OKX 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は移動平均クロスオーバーと SuperTrend フィルターを組み合わせています。Bollinger Bands が利益目標を提供し、ATR ベースのストップロスがリスクを制限します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := cross_up(EMA(SignalLength),EMA(BasisLength)) && C>SuperTrend
S := cross_down(EMA(SignalLength),EMA(BasisLength)) && C<SuperTrend
X_L := H>=BB.upper || C<=E-entry_ATR*StopAtrMultiplier
X_S := L<=BB.lower || C>=E+entry_ATR*StopAtrMultiplier
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| BasisLength | 30 |
| SignalLength | 20 |
| SupertrendPeriod | 20 |
| SupertrendMultiplier | 4 |
| BbLength | 30 |
| BbWidth | 3 |
| CooldownBars | 10 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |

## ソースコード

- [C#](CS/TwoMarsOkxStrategy.cs)
- [Python](PY/two_mars_okx_strategy.py)
