# Alligator + MA トレンドキャッチャー戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、ビル・ウィリアムズのAlligatorと200期間EMAトレンドフィルターを組み合わせたものです。価格がトレンドラインの上にあり、Alligatorのライン（リップス、ティース、ジョー）が上向きに揃っているときにロングポジションを開きます。価格がトレンドラインの下にあり、Alligatorのラインが下向きに揃っているときにショートポジションを開きます。逆の配列が発生したときにポジションを決済します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
median := (H+L)/2
jaw/teeth/lips := shifted_SMMA(median, respective_length, respective_shift)
L := lips>teeth>jaw && C>EMA(TrendlineLength)
S := lips<teeth<jaw && C<EMA(TrendlineLength)
X_L := lips<teeth<jaw
X_S := lips>teeth>jaw
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| JawLength | 13 |
| TeethLength | 8 |
| LipsLength | 5 |
| TrendlineLength | 200 |
| CandleType | 30 min |
| CooldownBars | 30 |
| JawShift | 8 |
| TeethShift | 5 |
| LipsShift | 3 |

## ソースコード

- [C#](CS/AlligatorMaTrendCatcherStrategy.cs)
- [Python](PY/alligator_ma_trend_catcher_strategy.py)
