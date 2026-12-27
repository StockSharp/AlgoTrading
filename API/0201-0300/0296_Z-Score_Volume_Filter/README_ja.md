# Z-Score Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

出来高が増えた状態で価格がバンド内に戻ったときに入ります。下からの復帰で買い、上からの復帰で売ります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。指標と統計窓全体の形成を待ち、標準偏差がゼロの場合は新規建てしません。統計には現在の標本を含め、母標準偏差を使います。

```text
n = LookbackPeriod
k = ZScoreThreshold
x = C
z = (C - μ) / σ
F = V ≥ VolumeFactor × SMA(V, LookbackPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ F
S: R+ ∧ F
X_L: z ≥ -ExitThreshold
X_S: z ≤ ExitThreshold
```

n と k は以下の窓幅と倍率のパラメーターです。R− / R+ は前の下限外 / 上限外から現在のバンド内への復帰を表し、極端な状態が続く間の新規建てではありません。

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

利確と損切りは約定価格から等距離です。`StopLossPercent` が両方の幅を決め、初期値は 2% です。実際の約定価格を基準にローカルで売買気配を監視し、全数量を成行で決済します。約定価格は発動価格と異なる場合があります。

## 既定のパラメーター

```text
LookbackPeriod = 20
ZScoreThreshold = 2.0
ExitThreshold = 0.3
VolumeFactor = 1.2
StopLossPercent = 2
CooldownBars = 100
CandleType = 5 min
```

## ソースコード

[C#](CS/ZScoreVolumeFilterStrategy.cs) | [Python](PY/zscore_volume_filter_strategy.py)
