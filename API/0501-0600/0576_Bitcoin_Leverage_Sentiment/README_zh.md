# Bitcoin Leverage Sentiment
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易已发布的比特币多空持仓比 Z 分数的穿越。`RatioHistoryFile` 必须指向真实 UTF-8 CSV，表头为 `Time,LongShortRatio`。发布时间必须为严格递增的 UTC 时间，比值须为使用小数点的正十进制数。默认空路径需要在启动前配置。价格 K 线不会替代情绪数据。

每根已完成价格 K 线仅消费在其收盘之前发布的记录。未来记录不可用，已消费记录不会重复触发信号。`ZLength` 个观测的均值和总体标准差包含当前发布值。窗口未就绪或标准差为零时无信号。

向上穿越 `LongEntry` 时目标为 `+Volume`，向下穿越 `ShortEntry` 时为 `−Volume`。多头在向下穿越 `LongExit` 时平仓，空头在向上穿越 `ShortExit` 时平仓。`TradeDirection = null` 允许双向，`Buy` 仅做多，`Sell` 仅做空。被禁止方向的反向信号可以平掉已有仓位，但不会开出被禁止的敞口。订单使用目标与实际成交仓位的完整差额，不设保护性止损。

若同一价格 K 线内有多个新发布比值，全部纳入窗口，并将最终 Z 分数与上一根价格 K 线的分数比较。中间发布值不会抹去收盘时仍有效的穿越。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
