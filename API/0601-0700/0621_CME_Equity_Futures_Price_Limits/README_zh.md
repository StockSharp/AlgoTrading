# CME 股指期货价格限制

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略计算 CME 股指期货的每日价格限制。在指定的小时捕捉参考价格，并计算向上/向下 5% 以及 -7%、-13%、-20% 的限制水平。结果输出到日志以供监控。

## 计算与执行规则

```text
new_UTC_date -> clear_reference
ManualReference > 0 -> reference = ManualReference
otherwise first_finished_candle_at_or_after_OffsetHour_UTC -> reference = close
freeze_reference_for_the_UTC_day
LimitUp5 = reference * 1.05; LimitDown5 = reference * 0.95
if ShowLimitDownLevels:
    LimitDown7 = reference * 0.93
    LimitDown13 = reference * 0.87
    LimitDown20 = reference * 0.80
orders = none
```

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
