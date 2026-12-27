# 带有200 EMA过滤的吊灯退出策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略使用基于ATR的吊灯退出水平来判定市场方向。只有当价格穿越方向水平且符合200周期EMA趋势过滤器时才执行交易。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
ATR = Wilder_ATR(AtrPeriod)
long_raw = highest(close if IsCloseExtremums else high, AtrPeriod) - AtrMultiplier * ATR
short_raw = lowest(close if IsCloseExtremums else low, AtrPeriod) + AtrMultiplier * ATR
long_stop = max(long_raw, previous_long_stop) if previous_close > previous_long_stop else long_raw
short_stop = min(short_raw, previous_short_stop) if previous_close < previous_short_stop else short_raw
close > previous_short_stop -> direction = +1
else close < previous_long_stop -> direction = -1
direction_flip -> target = +Volume if direction > 0 && close > EMA(close, EmaLength)
    else -Volume if direction < 0 && close < EMA(close, EmaLength) else 0
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `AtrPeriod` | `22` |
| `AtrMultiplier` | `3` |
| `IsCloseExtremums` | `true` |
| `EmaLength` | `200` |
| `CandleType` | `00:01:00` |
