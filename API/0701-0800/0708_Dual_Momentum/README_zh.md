# Dual Momentum — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

风险资产正收益且高于保护资产则持有风险资产，否则持有保护资产；必须先完全卖掉旧资产，再在下一同步观察买入新资产，两者只做多。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
riskyMomentum = riskyClose/riskyClose[Period]-1
safeMomentum = safeClose/safeClose[Period]-1
chooseRisky = riskyMomentum>0 && riskyMomentum>safeMomentum
rotation = sell entire old actual long; wait for completion; buy selected asset on next joined observation
```

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

外部序列必须显式配置为不同证券，使用规定的含义与单位；缺失值不推进联合信号。BTC/TON机制测试不是真实VIX、EPU、占比或财报历史。

保留公布默认值。内置2024年一个月数据无法满足2025年限定日历或12×30天、200周预热；专门测试验证这些限制，机制测试使用明确声明的较短周期或日期映射。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `30 d` |
| `Period` | `12` |
| `SafeSecurity` | `null` |
