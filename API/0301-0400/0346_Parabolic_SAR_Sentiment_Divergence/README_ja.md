# Parabolic SAR Sentiment Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
s=SAR(StartAf,MaxAf); div=divergence(H,L,published Sentiment,DivergenceLookback)
best=max(closed C since fill) for long; min(closed C since fill) for short

L_entry: div > 0 AND C > s
S_entry: div < 0 AND C < s
X_L: C < s OR C <= 0.98*best OR C >= 1.02*E
X_S: C > s OR C >= 1.02*best OR C <= 0.98*E
```

現在の足を除き、その前の互いに重ならない二つの DivergenceLookback 足の窓を比較します。価格の安値切り下げとその時点のオシレーター上昇を強気、高値切り上げとオシレーター低下を弱気とします。同値では先の極値を選び、強気の背離を優先します。

以下の CSV ヘッダーで SignalHistoryFile を指定します。PublishedAt は小数部七桁と Z を持つ .NET O 形式の UTC 時刻です。足の OpenTime 以前の最新公開値で、SignalMaxAge 以内のものだけを使います。Sentiment は [-1,1]、IV は正、OI とプット/コール比率は非負です。不正行や銘柄・公開時刻の重複は起動エラーになります。欠損や古い値では新規建てを停止し既存建玉を決済します。OHLC から因子を捏造しません。

```csv
PublishedAt,SecurityId,Sentiment
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`CooldownBars`

2% の追従ストップと 2% の利食いを確定足の終値で判定し、成行で決済します。基準は実際の約定建値から始まり、有利な終値にだけ追従します。足の途中で動作する標準保護注文は使いません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `StartAf` | `0.02m` |
| `MaxAf` | `0.2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |
| `DivergenceLookback` | `5` |

## ソースコード

[C#](CS/ParabolicSarSentimentDivergenceStrategy.cs) | [Python](PY/parabolic_sar_sentiment_divergence_strategy.py)
