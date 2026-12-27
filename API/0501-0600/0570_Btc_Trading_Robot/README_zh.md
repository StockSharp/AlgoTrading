# BTC 交易机器人

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

基于唐奇安通道的突破策略。当价格突破上轨时开多头，当价格跌破下轨时开空头。止盈和跟踪止损按当前价格的百分比计算。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
channel := prior BarsN candles, excluding current
session := UTC StartHour-EndHour, including overnight ranges
L := session && C>channel.high
S := session && C<channel.low
stop := E +/- StopLossPercent%
take := E +/- TakeProfitPercent%
trail := favorable_peak +/- TrailingPercent%
protection_scope := all_hours
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| StopLossPercent | 3 |
| TakeProfitPercent | 5 |
| CandleType | 1 min |
| BarsN | 20 |
| TrailingPercent | 2 |
| StartHour | 0 |
| EndHour | 24 |

## 源代码

- [C#](CS/BtcTradingRobotStrategy.cs)
- [Python](PY/btc_trading_robot_strategy.py)
