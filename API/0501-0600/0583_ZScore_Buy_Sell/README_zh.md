# Z-Score 买卖策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略利用Z-score检测价格相对移动平均线的极端偏离。
当Z-score超过阈值时开仓，并通过冷却期避免重复信号。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
z := (C-SMA(C,RollingWindow))/population_std(C,RollingWindow)
L := z<-ZThreshold && elapsed_bars_since_long>=CoolDown
S := z>ZThreshold && elapsed_bars_since_short>=CoolDown
population_std=0 => no_signal
opposite_eligible_signal => reverse_full_position
cooldown_clocks := separate_long_and_short
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| RollingWindow | 80 |
| ZThreshold | 2.8 |
| CoolDown | 5 |

## 源代码

- [C#](CS/ZScoreBuySellStrategy.cs)
- [Python](PY/z_score_buy_sell_strategy.py)
