# Dskyz DAFE MAtrix ATR Precision — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

可选EMA/SMA/WMA配合成交量、ATR、UTC时段及可选趋势过滤；ATR固定止损、目标与追踪优先退出，TradeQuantity为目标总量。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
MA(type) = EMA | SMA | WMA
long/short = sign(fastMA-slowMA), with optional EMA trend filter
entryFilters = V>=MinimumVolume && ATR*AtrMultiplier>=VolatilityThreshold && UTC session
stop/target/trail distances = ATR*[FixedStopAtrMultiplier,ProfitTargetAtrMultiplier,TrailingStopAtrMultiplier]
targetQuantity = +/-TradeQuantity
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `FastMaType` | `EMA` |
| `FastMaLength` | `9` |
| `SlowMaType` | `SMA` |
| `SlowMaLength` | `30` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `1` |
| `UseTrendFilter` | `true` |
| `TrendMaLength` | `100` |
| `MinimumVolume` | `0` |
| `VolatilityThreshold` | `0` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `TrailingStopAtrMultiplier` | `2` |
| `ProfitTargetAtrMultiplier` | `3` |
| `FixedStopAtrMultiplier` | `2` |
| `TradeQuantity` | `1` |
