# Bollinger Aroon 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
middle = SMA(C, BBLength); lower/upper = middle +/- BBMultiplier * SD_population(C, BBLength)
age = bars_since_most_recent_maximum(H, AroonLength); AroonUp = 100 * (AroonLength - age) / AroonLength
L: C < lower AND AroonUp > AroonConfirmation; X_L: C >= upper OR AroonUp < AroonStop
S = disabled
```

仅在指标完整形成后计算新的确定足。SMA 与总体标准差包含当前收盘；EMA 以 SMA 初始化，ATR/RSI 使用 Wilder 平滑。订单按实际仓位调整到 +Volume、-Volume 或零。重复时间及未完成订单不会产生重复下单。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

不另设止损或止盈；上述离场信号以市价单全平。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `CandleType` | `15 min` |
| `BBLength` | `20` |
| `BBMultiplier` | `2.0` |
| `AroonLength` | `288` |
| `AroonConfirmation` | `90` |
| `AroonStop` | `70` |

## 数据与执行

[C#](CS/BollingerAroonStrategy.cs) · [Python](PY/bollinger_aroon_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
