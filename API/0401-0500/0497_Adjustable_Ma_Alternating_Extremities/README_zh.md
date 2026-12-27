# 可调移动平均与交替极值策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略使用布林带模拟可调移动平均，并跟踪交替的极值。当价格突破上轨时开多单，当价格跌破下轨时开空单。极值状态交替变化，避免连续同方向交易。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := cross_up(H,BB.upper) && last_signal!=L
S := !L && cross_down(L,BB.lower) && last_signal!=S
last_signal := alternating_signal_state
opposite_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| Length | 50 |
| Multiplier | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |

## 源代码

- [C#](CS/AdjustableMaAlternatingExtremitiesStrategy.cs)
- [Python](PY/adjustable_ma_alternating_extremities_strategy.py)
