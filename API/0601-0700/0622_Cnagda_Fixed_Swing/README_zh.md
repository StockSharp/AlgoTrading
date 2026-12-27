# Cnagda Fixed Swing 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略使用 Heikin Ashi K 线并提供两种模式：
- **RSI**：在高成交量下 RSI 短期 EMA 上穿长期 EMA 时开仓。
- **Scalp**：基于 Heikin Ashi 收盘价的 EMA 与 WMA 交叉开仓。

止损设置在最近的摆动高/低，止盈按照固定风险回报倍数计算。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HA_close = (open + high + low + close) / 4
input = Wilder_RSI(HA_close, RsiLength) if IsRsiMode else HA_close
fast = EMA(input, FastLength)
slow = EMA(input, SlowLength) if IsRsiMode else WMA(input, SlowLength)
side = +1 if cross_up(fast, slow) else -1 if cross_down(fast, slow) else 0
flat && side != 0 && (!IsRsiMode || volume > SMA(volume, VolumeLength)) -> target = side * Volume
stop = lowest_raw_low(SwingLookback) for long; highest_raw_high(SwingLookback) for short
profit = actual_average_entry + side * RiskReward * max(0, side * (actual_average_entry - stop))
held -> exit_on_subsequent_high_low_stop_or_profit
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

保护价位以实际入场成交为基准。后续完成 K 线的 high/low 检查价位，并在完成后提交全仓市价平仓；同时触及时止损优先。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `IsRsiMode` | `true` |
| `SwingLookback` | `10` |
| `RiskReward` | `2` |
| `RsiLength` | `14` |
| `FastLength` | `5` |
| `SlowLength` | `20` |
| `VolumeLength` | `20` |
| `CandleType` | `00:01:00` |
