# Seasonality Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

SeasonalityHistoryFile は必須で、SecurityId,Month,Open,Close をヘッダーとする UTF-8 CSV です。Month は yyyy-MM、数値は小数点を使い価格は正値にします。対象銘柄の月重複や不正な行は起動を拒否し、他銘柄は無視します。S は過去 SeasonalityLookbackYears=10 年の同じ暦月のリターン平均で、MinimumSeasonalSamples=2 件以上が必要です。当年・未来の観測を除外し、閾値 0.5 はパーセントポイントです。Momentum の形成後にのみ SMA へ入力し、季節履歴不足なら新規建てしません。シグナル決済を含む全シグナル判断は注文後 120 本の待機に従いますが、独立したローカル標準 2% ストップは有効です。固定の季節点数表ではなく、実際の月次観測を指定してください。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

ローカルの標準ストップは実際の約定建値と以下の百分率を使い、買気配・売気配を監視して成行で全決済します。約定値は発動水準と異なる場合があります。利食いはありません。 `StopLossPercent`.

## 既定のパラメーター

```text
SeasonalityHistoryFile = 必須の UTF-8 CSV
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## ソースコード

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
