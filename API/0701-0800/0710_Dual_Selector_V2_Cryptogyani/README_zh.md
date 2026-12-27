# Dual Selector V2 Cryptogyani — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

模式1为SMA金叉及固定或激活追踪止盈；模式2增加完成的高周期SMA过滤，一次部分止盈后由ATR止损管理剩余仓位。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
entry = crossUp(SMA(C,FastLength),SMA(C,SlowLength))
selector1Exit = fixed A*(1+TakeProfitPercent/100)
    OR activated bestClose*(1-TrailingProfitPercent/100)
selector2Entry = entry && C>completedHTFSMA
selector2Exit = one partial profit at A*(1+TakeProfitPercent/100), then ATR stop
partialRemaining = floor(position*(1-PartialProfitPercent/100)/VolumeStep)*VolumeStep
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `StrategySelector` | `1` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `IsTrailingProfitEnabled` | `false` |
| `TakeProfitPercent` | `2` |
| `TrailingProfitPercent` | `1` |
| `PartialProfitPercent` | `50` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
