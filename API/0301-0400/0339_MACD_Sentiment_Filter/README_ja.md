# MACD Sentiment Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

MACD ヒストグラムがゼロを横切り、公表済みのセンチメントが同じ方向のしきい値を超えた場合に入ります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
h=MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
s=published Sentiment

L_entry: h[t-1] <= 0 AND h > 0 AND s > Threshold
S_entry: h[t-1] >= 0 AND h < 0 AND s < -Threshold
X_L: h <= 0 OR s < 0
X_S: h >= 0 OR s > 0
```

以下の CSV ヘッダーで SignalHistoryFile を指定します。PublishedAt は小数部七桁と Z を持つ .NET O 形式の UTC 時刻です。足の OpenTime 以前の最新公開値で、SignalMaxAge 以内のものだけを使います。Sentiment は [-1,1]、IV は正、OI とプット/コール比率は非負です。不正行や銘柄・公開時刻の重複は起動エラーになります。欠損や古い値では新規建てを停止し既存建玉を決済します。OHLC から因子を捏造しません。

```csv
PublishedAt,SecurityId,Sentiment
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`CooldownBars`

実際の約定価格を基準にローカルで売買気配を監視し、全数量を成行で決済します。約定価格は発動価格と異なる場合があります。

```text
SL = StopLoss %
TP = 2%
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `Threshold` | `0.5m` |
| `CooldownBars` | `24` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## ソースコード

[C#](CS/MacdWithSentimentFilterStrategy.cs) | [Python](PY/macd_with_sentiment_filter_strategy.py)
