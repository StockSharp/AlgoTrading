# 高级仓位管理策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在EMA交叉时入场，并通过三个止盈级别和可选的跟踪止损管理仓位。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
position=0 && cross_up(EMA(FastLength),EMA(SlowLength)) => target=Volume
position=0 && cross_down(EMA(FastLength),EMA(SlowLength)) => target=-Volume
Q := initial_quantity
q1 := floor_step(Q*FirstExitFraction); q2 := floor_step(Q*SecondExitFraction)
TP1 => remaining=Q-q1
TP2 => remaining=Q-q1-q2
TP3 || stop_loss || optional_trailing => remaining=0
E := actual_average_entry
order_quantity := floor_step(min(abs(target-position),MaxVolume))
next_chunk_requires := terminal_order && recorded_fills>=order.Volume-order.Balance
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

止盈阶段以初始目标仓位为基准。每笔订单遵守 MaxVolume；终态部分成交保留剩余目标和保护。

## 默认参数

| 参数 | 默认值 |
|---|---|
| FastLength | 10 |
| SlowLength | 20 |
| TakeProfitPercent | 3 |
| StopLossPercent | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |
| TakeProfit2Percent | 6 |
| TakeProfit3Percent | 9 |
| FirstExitFraction | 0.3333333333333333333333333333 |
| SecondExitFraction | 0.3333333333333333333333333333 |
| TrailingPercent | 0 |

## 源代码

- [C#](CS/AdvancedPositionManagementStrategy.cs)
- [Python](PY/advanced_position_management_strategy.py)
