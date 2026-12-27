# 颜色渐变框架策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略计算由红到绿的 RSI 渐变色，并交易 RSI 严格穿越 50 的信号。GradientColor 提供最新 ARGB 颜色；CalculateGradient 映射 [0,100] 内的 RSI。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
RSI = Wilder_RSI(close, RsiLength)
cross_up(RSI, 50) -> target = +Volume
cross_down(RSI, 50) -> target = -Volume
green = floor(255 * RSI / 100); red = 255 - green
GradientColor = ARGB(255, red, green, 0)
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `RsiLength` | `14` |
| `CandleType` | `00:01:00` |
