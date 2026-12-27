# Dynamic Breakout Master — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

前序Donchian突破或回踩需均线、RSI、量、ATR及时段确认；账户风险除以ATR止损距离决定数量，多个止损及反向条件退出。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
breakout = C>max(previous highs) || C<min(previous lows)
retest = candle retests latest breakout boundary and closes beyond it
filters = MA direction && RsiOversold<RSI<RsiOverbought
    && ATR>AtrMultiplier && V>mean(previous volumes) && UTC session
quantity = floor(min(AccountSize*RiskPerTrade/100/(ATR*StopAtrMultiplier),MaxVolume)/VolumeStep)*VolumeStep
exit = ATR stop/trail || RewardRatio target || RSI extreme || adverse MA alignment
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `DonchianLength` | `20` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `Ma1IsEma` | `true` |
| `Ma2IsEma` | `true` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `0` |
| `VolumeLength` | `20` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `RiskPerTrade` | `1` |
| `RewardRatio` | `2` |
| `AccountSize` | `100000` |
| `StopAtrMultiplier` | `2` |
| `TrailingStopAtrMultiplier` | `2` |
