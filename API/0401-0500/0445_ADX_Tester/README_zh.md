# ADX 与回归动量策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
m = linear_regression_slope(C, MomentumLength); a = ADX(AdxLength)
m_peak: m[t-1] > m[t-2] AND m[t-1] > m; a_peak: a[t-1] > a[t-2] AND a[t-1] > a
L: a > AdxKeyLevel AND ((m_peak AND a < a[t-1]) OR (a_peak AND m[t-1] < 0 AND m > m[t-1]))
X_L: a < AdxKeyLevel OR (IsMomentumExitEnabled AND m_peak); exits take priority; S = disabled
```

仅在指标完整形成后计算新的确定足。SMA 与总体标准差包含当前收盘；EMA 以 SMA 初始化，ATR/RSI 使用 Wilder 平滑。订单按实际仓位调整到 +Volume、-Volume 或零。重复时间及未完成订单不会产生重复下单。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

不另设止损或止盈；上述离场信号以市价单全平。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `CandleType` | `30 min` |
| `AdxLength` | `14` |
| `AdxKeyLevel` | `20` |
| `CooldownBars` | `10` |
| `MomentumLength` | `20` |
| `IsMomentumExitEnabled` | `true` |

## 数据与执行

[C#](CS/AdxTesterStrategy.cs) · [Python](PY/adx_tester_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
