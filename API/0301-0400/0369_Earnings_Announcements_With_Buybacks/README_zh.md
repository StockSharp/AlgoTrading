# Earnings Announcements With Buybacks 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile 为必填。PublishedAt 用 UTC .NET O，EventDate 用 yyyy-MM-dd，BuybackActive 为 0 或 1。每个事件只采用实际足收盘前已发布的最新更新。偏移按周一至周五计算，每个已知事件仅以 Volume 入场一次，计划离场全平实际仓位，待处理订单阻止重复。不使用虚构报告周期或价格回购代理。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — 必需路径 |

## 数据与执行

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
