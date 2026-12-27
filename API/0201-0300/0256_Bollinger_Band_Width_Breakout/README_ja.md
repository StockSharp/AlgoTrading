# Bollinger Band Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Bollinger Bands の統計的なブレイクアウトを売買します。方向と決済条件は数式に示します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。指標と統計窓全体の形成を待ち、標準偏差がゼロの場合は新規建てしません。統計には現在の標本を含め、母標準偏差を使います。

```text
n = AvgPeriod
k = Multiplier
P = SMA(C, BollingerLength)
x = 2 × BollingerDeviation × SD(C, BollingerLength)
ATR₀ = ATR(BollingerLength)[t₀]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > P
S: x > B+ ∧ C < P
X_L: x ≤ μ ∨ C ≤ E - StopMultiplier × ATR₀
X_S: x ≤ μ ∨ C ≥ E + StopMultiplier × ATR₀
```

n と k は以下の窓幅と倍率のパラメーターです。

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

ATR 距離は新規建てシグナル時に固定します。実際の平均約定建値からストップを計算し、確定足の終値で判定して成行決済します。追従はせず、利食いもありません。

## 既定のパラメーター

```text
BollingerLength = 20
BollingerDeviation = 2.0
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopMultiplier = 2
```

## ソースコード

[C#](CS/BollingerWidthBreakoutStrategy.cs) | [Python](PY/bollinger_band_width_breakout_strategy.py)
