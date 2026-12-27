# Bar Balance 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略衡量每根K线内部向上与向下波动的平衡。正值表示多头占优，负值表示空头压力。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
balance := H=L ? 0 : (C-O)/(H-L)
average := SMA(balance,BalanceLength)
L := balance>0 && average>0
S := balance<0 && average<0
opposite_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CooldownBars | 350 |
| CandleType | 1 min |
| BalanceLength | 20 |

## 源代码

- [C#](CS/BarBalanceStrategy.cs)
- [Python](PY/bar_balance_strategy.py)
