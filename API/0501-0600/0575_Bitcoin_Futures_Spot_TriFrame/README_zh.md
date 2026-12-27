# Bitcoin Futures–Spot Tri-Frame
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

根据原始价差 `F − S` 交易期货端。`Security` 为期货，`SpotSecurity` 为报价货币相同的另一现货品种，两个数据源均须提供已完成 K 线。仅配对 UTC 开盘时间完全一致的数据，不向前填充缺失价格。

三个周期分别使用各自 `Length` 个样本计算均值和总体标准差，包含最新已完成价差。第二、第三周期必须依次增大，且为基础周期的整数倍。只有包含全部基础配对且到达末端边界的高周期才能完成。两次完成之间沿用最后一个已完成 Z 分数；未完成周期不产生信号。

三个分数全部严格高于 `ZThreshold` 时，目标仓位为 `+Volume`；全部低于 `−ZThreshold` 时为 `−Volume`，否则不选择新方向。反转订单数量是目标与实际成交仓位之差。`HoldDays` 从首次入场成交起按日历时间计算并平掉剩余仓位。可选原生 `TakeProfitPercent`、`StopLossPercent` 根据实际期货成交计算；零表示关闭对应保护。

即使现货报价停止，也会在已完成期货 K 线上检查持仓期限。退出所在 K 线不会重新开仓，原生保护退出使用市价订单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
