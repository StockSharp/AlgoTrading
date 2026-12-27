# CCI + EMA 策略（百分比或 ATR TP/SL）

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略将商品通道指数（CCI）与可选的 EMA 趋势过滤和 RSI 确认结合使用。
当 CCI 离开极端区域并且可选过滤器允许时开仓。
止盈和止损可以按入场价的百分比计算，也可以使用 ATR 及风险收益比来确定。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
TP = (high + low + close) / 3
CCI = (TP - SMA(TP, CciLength)) / (0.015 * mean_absolute_deviation(TP, CciLength))
EMA = EMA(close, EmaLength); Wilder_RSI = Wilder_RSI(close, RsiLength)
signal_Wilder_ATR = Wilder_ATR(AtrLength)
long = cross_up(CCI, Oversold) && (!IsEmaFilterEnabled || close > EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI < RsiOversold)
short = cross_down(CCI, Overbought) && (!IsEmaFilterEnabled || close < EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI > RsiOverbought)
flat && (long || short) -> target = side * Volume
distance = signal_Wilder_ATR * AtrMultiplier if IsAtrRisk else actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
held -> exit_on_subsequent_high_low_stop_or_profit
held_long && cross_up(CCI, Overbought) -> target = 0
held_short && cross_down(CCI, Oversold) -> target = 0
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

保护价位以实际入场成交为基准。后续完成 K 线的 high/low 检查价位，并在完成后提交全仓市价平仓；同时触及时止损优先。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CciLength` | `20` |
| `Oversold` | `-100` |
| `Overbought` | `100` |
| `IsEmaFilterEnabled` | `true` |
| `EmaLength` | `200` |
| `IsRsiFilterEnabled` | `false` |
| `RsiLength` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `IsAtrRisk` | `true` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `CandleType` | `00:01:00` |
