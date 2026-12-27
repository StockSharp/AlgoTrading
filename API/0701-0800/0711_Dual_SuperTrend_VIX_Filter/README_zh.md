# Dual SuperTrend VIX Filter — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

双SuperTrend同向；启用VIX时多头需高于均值，空头需高于均值加标准差缓冲且上升；任一趋势反转即退出。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
long = both SuperTrends up && (!UseVixFilter || VIX>mean(VIX,Lookback))
short = both SuperTrends down && (!UseVixFilter ||
    VIX>mean+StdDevMultiplier*SD && VIX>VIX[TrendPeriod])
exitLong = either SuperTrend down; exitShort = either SuperTrend up
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

外部序列必须显式配置为不同证券，使用规定的含义与单位；缺失值不推进联合信号。BTC/TON机制测试不是真实VIX、EPU、占比或财报历史。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `SupertrendLength1` | `13` |
| `SupertrendMultiplier1` | `3.5` |
| `SupertrendLength2` | `8` |
| `SupertrendMultiplier2` | `5` |
| `UseVixFilter` | `true` |
| `VixSecurity` | `null` |
| `Lookback` | `252` |
| `TrendPeriod` | `10` |
| `StdDevMultiplier` | `1` |
| `EnableLong` | `true` |
| `EnableShort` | `true` |
