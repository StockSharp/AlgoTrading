# アダプティブ RSI 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

アダプティブ RSI 戦略は、Relative Strength Index から平滑化係数を導出します。RSI がニュートラルレベルの 50 から乖離すると係数が増加し、アダプティブ RSI が価格をより密に追跡します。50 付近では係数が小さくなり、曲線が滑らかになります。アダプティブ RSI が上向きに転じたときにロングポジションが建てられ、下向きに転じたときにショートポジションが建てられます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
a := abs(RSI(Length)-50)/50
A[first_formed_RSI] := C
A[t] := a*C[t]+(1-a)*A[t-1]
L := slope[t-1]<=0 && slope[t]>0
S := slope[t-1]>=0 && slope[t]<0
opposite_slope_signal => reverse_full_position
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| Length | 14 |
| CooldownBars | 15 |

## ソースコード

- [C#](CS/AdaptiveRsiStrategy.cs)
- [Python](PY/adaptive_rsi_strategy.py)
