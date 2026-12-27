# Engulfing & Pin Bar Breakout Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

直前の足がシグナルで、次の確定終値だけが高値・安値の突破を確認します。ピンバーは実体がゼロでなく、一方のひげが実体の 2 倍以上、他方が実体以下です。包み足は反対方向の実体を比較し、境界の一致も含みます。ストップはシグナルの反対端に固定し、利食いは実際の平均建値のリスクから既定で買い 5R、売り 4R とします。

RiskPercent は資金比率で、0.02 は 2% です。Portfolio.CurrentValue と確認終値からシグナルストップまでの距離で数量を求め、Volume を上限として VolumeStep 単位で切り捨てます。数量ゼロなら発注しません。約定時のギャップで実際のリスクが変わる場合があります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

決済水準は確定足の終値でのみ判定し、実際の全建玉を成行決済します。足の途中で触れただけでは発動せず、水準どおりの約定も保証しません。

## 既定のパラメーター

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## ソースコード

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
