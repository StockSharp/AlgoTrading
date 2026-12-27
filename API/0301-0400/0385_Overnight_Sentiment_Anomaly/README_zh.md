# 隔夜情绪异常策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — 必需路径 |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## 数据与执行

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile 必填并使用以下 CSV 标题。Sentiment 在 [-1,1]，PublishedAt 使用 UTC .NET O，重复发布时间/证券组合会被拒绝。收盘时只读取实际足确收盘前已发布且未超过 MaxAge 的最新值。超过 EntryThreshold 时每天最多买入一次，在后续工作日 SessionOpen 之后的首根确定足全平实际仓位。周五持仓可跨周末，不另设止损或止盈。

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
