# 布林带 SMA 20-2 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

本策略使用基于20期简单移动平均线和2倍标准差的布林带。当收盘价向上穿越下轨时做多；当收盘价向下跌破上轨时做空。没有明确止损，出现相反信号时反向开仓。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
mean = SMA(close, BollingerLength)
sd = population_STD(close, BollingerLength)
lower = mean - BollingerMultiplier * sd
upper = mean + BollingerMultiplier * sd
cross_up(close, lower) -> target = +Volume
cross_down(close, upper) -> target = -Volume
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
