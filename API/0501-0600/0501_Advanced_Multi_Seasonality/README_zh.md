# 高级多季节性策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略根据预设的季节性周期进行交易。最多可配置四个周期，每个周期拥有独立的入场日期、持有天数和方向。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
Periods := [MM-dd|holdingDays|Buy/Sell], 1..4
active := UTC_date in [period.start, period.start+holdingDays)
period := first_configured_active_period
target := active ? period.side*Volume : 0
expired_period => target=0
overlap_priority := configuration_order
calendar := UTC; year_boundary=true; leap_day=true
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

启动前设置 Periods。按 UTC 日历天计算，处理跨年和闰日；重叠时先配置的期间优先。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 d |
| Periods | [] |

## 源代码

- [C#](CS/AdvancedMultiSeasonalityStrategy.cs)
- [Python](PY/advanced_multi_seasonality_strategy.py)
