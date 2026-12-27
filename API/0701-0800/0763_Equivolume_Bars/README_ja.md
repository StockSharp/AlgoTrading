# Equivolume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

分母は現在足を除く直前 Lookback 本の出来高合計です。分母ゼロや同時線では新規建てしません。決済を優先し、同じ足で決済と再建てを行いません。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
V₋ = Σ(V[t−j], j=1..Lookback)
r = V[t] / V₋

L: r > VolumeThreshold ∧ C > O
S: r > VolumeThreshold ∧ C < O
X_L: r < VolumeThreshold ∨ C < O
X_S: r < VolumeThreshold ∨ C > O
```

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

```text
Lookback = 20
VolumeThreshold = 0.1
CandleType = 1 min
```

## ソースコード

[C#](CS/EquivolumeBarsStrategy.cs) | [Python](PY/equivolume_bars_strategy.py)
