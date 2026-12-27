# Volatility Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

価格変化を ATR で割り、直近の変動幅を基準に勢いを測ります。統計的な範囲を抜けた方向にポジションを取ります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。指標と統計窓全体の形成を待ち、標準偏差がゼロの場合は新規建てしません。統計には現在の標本を含め、母標準偏差を使います。

```text
n = LookbackPeriod
k = DeviationMultiplier
x[t] = (C[t] - C[t−MomentumPeriod]) / ATR(AtrPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+
S: x < 0 ∧ x < B−
X_L: x ≤ μ
X_S: x ≥ μ
```

n と k は以下の窓幅と倍率のパラメーターです。

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

トレーリングストップは買い建て後の最高値、売り建て後の最安値に追随します。`StopLoss` の初期値は価格単位で 2 です。割合でも指定できます。発動すると全数量を成行で決済します。

## 既定のパラメーター

```text
MomentumPeriod = 14
AtrPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLoss = new Unit(2, UnitTypes.Absolute)
CandleType = 5 min
```

## ソースコード

[C#](CS/VolatilityAdjustedMomentumStrategy.cs) | [Python](PY/volatility_adjusted_momentum_strategy.py)
