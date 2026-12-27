# 状態認識型MAクロス戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、ベースEMAの傾きと相対的な位置に基づいて異なる移動平均ペアを選択します。選択した高速MAが対応する低速MAを上抜けるとロングポジションを建て、下抜けるとクローズします。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
rising := base_EMA[t]>base_EMA[t-SlopeLookback]
above := C>=base_EMA[t]
pair := (rising,above) selects {trend,retrace,counter,bear}_EMA_pair
L := cross_up(selected_fast,selected_slow)
S := false
X_L := cross_down(selected_fast,selected_slow)
previous_and_current_values := same_selected_pair
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

SlopeLookback により基準 EMA の傾きと価格位置を分離します。1 本の傾きでは 4 状態すべてを作れません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| FastLength | 15 |
| SlowLength | 45 |
| CooldownBars | 350 |
| BaseLength | 100 |
| RetraceFastLength | 10 |
| RetraceSlowLength | 30 |
| CounterFastLength | 20 |
| CounterSlowLength | 60 |
| BearFastLength | 30 |
| BearSlowLength | 90 |
| SlopeLookback | 5 |

## ソースコード

- [C#](CS/StateAwareMaCrossStrategy.cs)
- [Python](PY/state_aware_ma_cross_strategy.py)
