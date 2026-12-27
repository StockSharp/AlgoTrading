# ベータ加重 MA 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Beta Weighted MA (BWMA) 戦略は、ベータ分布を使用して最近の価格を重み付けし、alpha および beta パラメータでラグと平滑度を調整できる移動平均を生成します。この戦略は、価格が BWMA を上抜けたときにロングポジションを、下抜けたときにショートポジションを建てます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
x[j] := (j+0.5)/Length
w[j] := x[j]^(Alpha-1)*(1-x[j])^(Beta-1)
BetaMA := sum(C[t-j]*w[j])/sum(w)
Alpha>0; Beta>0
L := cross_up(C,BetaMA)
S := cross_down(C,BetaMA)
opposite_signal => reverse_full_position
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| Length | 50 |
| Alpha | 3 |
| Beta | 3 |
| CandleType | 30 min |
| CooldownBars | 10 |

## ソースコード

- [C#](CS/BetaWeightedMaStrategy.cs)
- [Python](PY/beta_weighted_ma_strategy.py)
