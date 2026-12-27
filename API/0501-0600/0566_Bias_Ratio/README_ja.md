# バイアス比率戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

バイアス比率戦略は、長期移動平均線からの価格乖離に基づくブレイクアウトを取引します。終値を指数移動平均線（EMA）と単純移動平均線（SMA）の両方と比較します。価格がEMAを指定した比率だけ上回るとロングポジションを建て、価格がSMAを同じ比率だけ下回るとショートポジションを建てます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := C/EMA(MaPeriod)>=1+BiasThreshold
S := C/SMA(MaPeriod)<=1-BiasThreshold
BiasThreshold := raw_ratio
opposite_signal => reverse_full_position
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| MaPeriod | 200 |
| BiasThreshold | 0.025 |

## ソースコード

- [C#](CS/BiasRatioStrategy.cs)
- [Python](PY/bias_ratio_strategy.py)
