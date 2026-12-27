# オーバーナイト・センチメント・アノマリー戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — 必須パス |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## データと約定

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile は以下の CSV ヘッダーで必須です。Sentiment は [-1,1]、PublishedAt は UTC の .NET O とし、公開時刻・銘柄の重複を拒否します。セッション終了時点で実際の足の確定までに公開された MaxAge 以内の最新値だけを読みます。EntryThreshold を超えれば日付ごとに一度買い、後続の平日の SessionOpen 以降の最初の確定足で実際の全建玉を決済します。金曜の保有は週末を越える場合があります。独立したストップや利食いはありません。

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
