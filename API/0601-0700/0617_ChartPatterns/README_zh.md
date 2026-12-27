# 图表形态策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略根据连续K线的高点和低点识别简单的上升通道和下降通道。当出现更高的高点和更高的低点时买入，当出现更低的高点和更低的低点时卖出。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
high > previous_high && low > previous_low -> target = +Volume
high < previous_high && low < previous_low -> target = -Volume
otherwise -> hold_actual_position
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `00:01:00` |
