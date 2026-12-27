# Correlation Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

異なる 2 銘柄と同じ足周期が必要です。OpenTime が一致する確定終値の価格水準だけで Pearson 相関を求めます。両ストリームが時刻を通過した未対応の古い足は破棄します。乖離は連続した対応ペアの 1 段階相対リターンを比較します。売買は主銘柄だけで、2 本のヘッジは組みません。第 2 ストリームは必須入力であり、自動取得する外部指数ではありません。統計は現在の完全な移動窓と母標準偏差を使います。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
a[t],b[t]: equal OpenTime
q = Pearson(a,b,CorrelationPeriod)
μ = mean(q,LookbackPeriod)
σ = SD(q,LookbackPeriod)
z = σ > 0 ? (q-μ)/σ : 0
D = a[t]/a[t−1] - b[t]/b[t−1]
R = z[t−1] < -DeviationThreshold ∧ z[t] ≥ -DeviationThreshold

L: R ∧ D ≤ -DivergenceThreshold
S: R ∧ D ≥ DivergenceThreshold
X_L: z ≥ -ExitThreshold ∨ D ≥ -DivergenceThreshold/2
X_S: z ≥ -ExitThreshold ∨ D ≤ DivergenceThreshold/2
```

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

ローカルの標準ストップは実際の約定建値と以下の百分率を使い、買気配・売気配を監視して成行で全決済します。約定値は発動水準と異なる場合があります。利食いはありません。 `StopLossPercent`.

## 既定のパラメーター

```text
Security2Id = Paths.HistoryDefaultSecurity2
CorrelationPeriod = 20
LookbackPeriod = 20
DeviationThreshold = 2
ExitThreshold = 0.15
DivergenceThreshold = 0.003
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## ソースコード

[C#](CS/CorrelationMeanReversionStrategy.cs) | [Python](PY/correlation_mean_reversion_strategy.py)
