# Enhanced Ichimoku Cloud Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

日付範囲は両端を含み UTC が必要です。転換線・基準線は現在の窓、雲は Displacement 本前までの窓を使い、突破は BreakoutLookback 本前の単一足の高値と比較します。日足の既定値では売買前に 252 本が必要です。同梱の 1 か月分では不足するため、専用テストは明示的に短い設定を使い、既定値は別途検証します。買い建てのみです。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
mid(n,t) = (max(H[t−n+1..t]) + min(L[t−n+1..t])) / 2
T = mid(ConversionPeriods,t)
K = mid(BasePeriods,t)
A = (mid(ConversionPeriods,t−Displacement) + mid(BasePeriods,t−Displacement)) / 2
B = mid(LaggingSpan2Periods,t−Displacement)
F = EMA(C,EmaPeriod)
active = StartDate ≤ OpenTime ≤ EndDate

L: active ∧ T > K ∧ A > B ∧ C > H[t−BreakoutLookback] ∧ C > F
S: —
X_L: ¬active ∨ T < K
X_S: —
```

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

```text
ConversionPeriods = 7
BasePeriods = 211
LaggingSpan2Periods = 120
Displacement = 41
EmaPeriod = 171
BreakoutLookback = 25
StartDate = 2018-01-01 UTC
EndDate = 2069-12-31 UTC
CandleType = 1 d
```

## ソースコード

[C#](CS/EnhancedIchimokuCloudStrategy.cs) | [Python](PY/enhanced_ichimoku_cloud_strategy.py)
