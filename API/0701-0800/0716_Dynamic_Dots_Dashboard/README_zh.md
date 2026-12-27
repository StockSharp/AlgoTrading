# Dynamic Dots Dashboard — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

因果位移Ichimoku云与两条真正零延迟EMA分别投票，多数票决定方向，DashboardScore输出有符号总分。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
mid(n) = (max(H,n)+min(L,n))/2
spanA = (mid(TenkanLength)+mid(KijunLength))/2
spanB = mid(SenkouLength); cloud uses spans from Displacement bars earlier
ZLEMA(n) = EMA(2*C-C[floor((n-1)/2)],n)
DashboardScore = cloudVote + sign(C-fastZLEMA) + sign(C-slowZLEMA)
direction = sign(DashboardScore); zero score holds position
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

连接图表时，总投票分数还会绘制在单独区域。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `TenkanLength` | `9` |
| `KijunLength` | `26` |
| `SenkouLength` | `52` |
| `Displacement` | `26` |
| `ZeroLagFastLength` | `10` |
| `ZeroLagSlowLength` | `30` |
