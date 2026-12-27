# EMA Shift Parallel — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

快EMA分别下移或上移后交叉产生多空信号；方向独立开关、实际成交基准的分侧止损和激活追踪及可选反向平仓。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
longLine = fastEMA*(1-LongShiftPercent/100)
shortLine = fastEMA*(1+ShortShiftPercent/100)
long = IsLongEnabled && crossUp(longLine,slowEMA)
short = IsShortEnabled && crossDown(shortLine,slowEMA)
stop = A*sideStopPercent/100
trailActive = favorable(bestClose-A)>=A*sideTrailingActivationPercent/100
trailDistance = A*sideTrailingOffsetPercent/100
exit = stop || activated trail || (IsCloseSignalEnabled && adverse side-line cross)
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `FastEmaLength` | `10` |
| `SlowEmaLength` | `30` |
| `LongShiftPercent` | `0.1` |
| `ShortShiftPercent` | `0.1` |
| `LongStopPercent` | `2` |
| `ShortStopPercent` | `2` |
| `LongTrailingActivationPercent` | `1` |
| `ShortTrailingActivationPercent` | `1` |
| `LongTrailingOffsetPercent` | `0.5` |
| `ShortTrailingOffsetPercent` | `0.5` |
| `IsCloseSignalEnabled` | `true` |
