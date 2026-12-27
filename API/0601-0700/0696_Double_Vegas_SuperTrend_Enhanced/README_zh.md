# Double Vegas SuperTrend Enhanced — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

两个SuperTrend乘数按Vegas窗口相对波动自适应；方向选择、可选持有天数及百分比止盈止损共同管理实际成交仓位。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
adapt_i = Multiplier_i*(1+VolatilityAdjustment_i*SD(C,VegasWindow_i)/mean(C,VegasWindow_i))
ST_i = SuperTrend(ATR(AtrPeriod_i),adapt_i)
long/short = both ST directions agree && TradeDirection allows entry
TPSLCondition = Both | Stop | Profit | None
holdExit = UseHoldDays && CurrentTime-firstActualFillTime>=HoldDays*24h
firstActualFillTime resets when a filled order changes the position side
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `VegasWindow1` | `20` |
| `Multiplier1` | `3` |
| `VolatilityAdjustment1` | `1` |
| `AtrPeriod2` | `20` |
| `VegasWindow2` | `40` |
| `Multiplier2` | `4` |
| `VolatilityAdjustment2` | `1` |
| `TradeDirection` | `Both` |
| `UseHoldDays` | `false` |
| `HoldDays` | `5` |
| `TPSLCondition` | `Both` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
