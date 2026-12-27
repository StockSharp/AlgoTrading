# Overnight Sentiment Anomaly Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — Required path |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## Inputs and execution

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile is required and uses the CSV header below. Sentiment must be in [-1,1], PublishedAt must use UTC .NET O, and duplicate publication/security pairs are rejected. At the session close, read only the latest value already published by the actual candle close and not older than MaxAge. Buy once per date when it exceeds EntryThreshold and close the actual position on the first finished candle after SessionOpen of a later weekday. Friday holdings can remain through the weekend. There is no separate stop or take profit.

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
