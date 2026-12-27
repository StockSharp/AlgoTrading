# Earnings Splits Dividends — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

订阅市场新闻，按完整单词过滤财报、拆股及股息；支持独立开关、去重与日志，不发送交易订单。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C#与Python输出相同计算结果。完成的观察按发布时间同步。该模块生成报告数据，不发送交易订单。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

