# Ichimoku Cloud Width Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Ichimoku が移動偏差バンド内へ戻る動きを売買します。方向と決済条件は数式に示します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。指標と統計窓全体の形成を待ち、標準偏差がゼロの場合は新規建てしません。統計には現在の標本を含め、母標準偏差を使います。

```text
n = LookbackPeriod
k = DeviationMultiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: (R− ∨ R+) ∧ C > max(A,B)
S: (R− ∨ R+) ∧ C < min(A,B)
X_L: x ≥ μ
X_S: x ≤ μ
```

n と k は以下の窓幅と倍率のパラメーターです。R− / R+ は前の下限外 / 上限外から現在のバンド内への復帰を表し、極端な状態が続く間の新規建てではありません。

A と B は StockSharp 一目均衡表指標のシフト済み先行スパン値です。価格が雲の内部にある場合は新規建てしません。

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

ローカルの標準ストップは実際の約定建値と以下の百分率を使い、買気配・売気配を監視して成行で全決済します。約定値は発動水準と異なる場合があります。利食いはありません。 `StopLossPercent`.

## 既定のパラメーター

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## ソースコード

[C#](CS/IchimokuCloudWidthMeanReversionStrategy.cs) | [Python](PY/ichimoku_cloud_width_mean_reversion_strategy.py)
