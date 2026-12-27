# Donchian Sentiment Spike

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

終値が直前のドンチャン・チャネルを抜け、公表済みセンチメントも同じ方向に大きく動いた場合に入ります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
s=published Sentiment; mu=SMA(s,SentimentPeriod); sigma=SD(s,SentimentPeriod)
mid=(U[t-1]+D[t-1])/2

L_entry: C > U[t-1] AND s > mu+SentimentMultiplier*sigma
S_entry: C < D[t-1] AND s < mu-SentimentMultiplier*sigma
X_L: C < mid OR s < 0
X_S: C > mid OR s > 0
```

以下の CSV ヘッダーで SignalHistoryFile を指定します。PublishedAt は小数部七桁と Z を持つ .NET O 形式の UTC 時刻です。足の OpenTime 以前の最新公開値で、SignalMaxAge 以内のものだけを使います。Sentiment は [-1,1]、IV は正、OI とプット/コール比率は非負です。不正行や銘柄・公開時刻の重複は起動エラーになります。欠損や古い値では新規建てを停止し既存建玉を決済します。OHLC から因子を捏造しません。

```csv
PublishedAt,SecurityId,Sentiment
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

実際の約定価格を基準にローカルで売買気配を監視し、全数量を成行で決済します。約定価格は発動価格と異なる場合があります。

```text
SL = StopLoss %
TP = 2%
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `DonchianPeriod` | `20` |
| `SentimentPeriod` | `20` |
| `SentimentMultiplier` | `2m` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## ソースコード

[C#](CS/DonchianWithSentimentSpikeStrategy.cs) | [Python](PY/donchian_with_sentiment_spike_strategy.py)
