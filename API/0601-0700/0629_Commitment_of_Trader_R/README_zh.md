# Commitment of Trader R 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略基于 Williams %R 指标，并可选使用 SMA 趋势过滤器。当 %R 超过上阈值且价格高于 SMA 时开多；当 %R 跌破下阈值且价格低于 SMA 时开空。指示器离开信号区域时平仓。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
high = highest_high(WilliamsPeriod); low = lowest_low(WilliamsPeriod)
R = -100 * (high - close) / (high - low)
flat_range -> no_signal
held_long && R < UpperThreshold -> target = 0
held_short && R > LowerThreshold -> target = 0
otherwise R > UpperThreshold && (!SmaEnabled || close > SMA(close, SmaLength)) -> target = +Volume
otherwise R < LowerThreshold && (!SmaEnabled || close < SMA(close, SmaLength)) -> target = -Volume
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `WilliamsPeriod` | `252` |
| `UpperThreshold` | `-10` |
| `LowerThreshold` | `-90` |
| `SmaEnabled` | `true` |
| `SmaLength` | `200` |
| `CandleType` | `1.00:00:00` |
