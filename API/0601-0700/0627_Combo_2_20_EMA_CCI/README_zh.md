# 组合 2/20 EMA 与 CCI 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略结合 2/20 EMA 信号与 CCI 趋势确认。当两个指标同时看涨时开多仓，同时看跌时开空仓，否则平仓。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
fast = EMA(close, FastEmaLength)
slow = EMA(close, SlowEmaLength)
CCI = typical_price_CCI(CciLength)
target = +Volume if fast > slow && CCI > 0
    else -Volume if fast < slow && CCI < 0 else 0
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `FastEmaLength` | `2` |
| `SlowEmaLength` | `20` |
| `CciLength` | `20` |
| `CandleType` | `00:01:00` |
