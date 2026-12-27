# Supertrend Reversal Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

形成済み Supertrend の方向変化のみでシグナルを出します。CooldownBars=500 はシグナル注文後の次の確定足 500 本で新規建てを止め、既定の 15 分足を維持します。待機中でも逆転は既存建玉を閉じますが、反対建玉は開きません。待機外では反対符号の完全な Volume まで反転します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
P = SuperTrend(Period,Multiplier)
u[t] = C[t] > P[t]

L: ¬u[t−1] ∧ u[t]
S: u[t−1] ∧ ¬u[t]
X_L: S ⇒ cooldown ? 0 : -Volume
X_S: L ⇒ cooldown ? 0 : +Volume
```

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

```text
Period = 10
Multiplier = 3.0
CandleType = 15 min
CooldownBars = 500
```

## ソースコード

[C#](CS/SupertrendReversalStrategy.cs) | [Python](PY/supertrend_reversal_strategy.py)
