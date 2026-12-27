# 经典裸 Z-Score 套利策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略利用 Z-Score 交易两资产的价差。当价差的 z 分数高于正阈值时，策略卖出第一个资产并买入第二个资产。当 z 分数低于负阈值时，策略买入第一个资产并卖出第二个资产。当 z 分数回到零附近时平仓。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
require SecondSecurity != null && SecondSecurity.Id != Security.Id
sample = primary_close - secondary_close
accept_only_finished_samples_with_identical_UTC_open_times
z = (sample - SMA(sample, LookbackPeriod)) / population_STD(sample, LookbackPeriod)
population_STD == 0 -> z = 0
flat && z > ZScoreThreshold -> targets = (-Volume, +Volume)
flat && z < -ZScoreThreshold -> targets = (+Volume, -Volume)
long_primary && z >= 0 -> targets = (0, 0)
short_primary && z <= 0 -> targets = (0, 0)
each_leg_order = target[leg] - actual_own_filled_position[leg]
wait_until_both_previous_orders_finish
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `LookbackPeriod` | `20` |
| `ZScoreThreshold` | `2` |
| `SecondSecurity` | `null` |
| `CandleType` | `00:01:00` |
