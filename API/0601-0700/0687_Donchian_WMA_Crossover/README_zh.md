# Donchian WMA Crossover — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

仅2025年做多：Donchian下轨上穿WMA入场；实际入场价获利0.01%、下穿且WMA下降或离开指定年份时退出。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
D = min(L,DonchianLength); W = WMA(C,WmaLength)
long = year(OpenTime)==TradingYear && crossUp(D,W)
exit = C>=A*(1+TakeProfitPercent/100)
    || (crossDown(D,W) && W<prior(W)) || year(OpenTime)!=TradingYear
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

保留公布默认值。内置2024年一个月数据无法满足2025年限定日历或12×30天、200周预热；专门测试验证这些限制，机制测试使用明确声明的较短周期或日期映射。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 min` |
| `DonchianLength` | `7` |
| `WmaLength` | `62` |
| `TakeProfitPercent` | `0.01` |
| `TradingYear` | `2025` |
