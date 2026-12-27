# 比特币指数收益策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当快速EMA上穿慢速EMA时，策略做多。仓位大小根据账户权益的风险百分比计算。出场条件包括EMA下穿、止损、止盈或追踪止损。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := cross_up(EMA(FastLength),EMA(SlowLength)); S := false
equity := starting_equity+PnL
risk_budget := equity*RiskPercent/100
risk_per_unit := signal_C*RiskPercent/100
quantity := floor_step(min(risk_budget/risk_per_unit,MaxVolume))
X_L := EMA_cross_down || C<=E*(1-RiskPercent/100) || C>=E*(1+RiskPercent*RewardMultiplier/100) || C<=peak_close*(1-TrailingPercent/100)
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| FastLength | 9 |
| SlowLength | 21 |
| CandleType | 1 min |
| RiskPercent | 1 |
| RewardMultiplier | 2 |
| TrailingPercent | 0.5 |

## 源代码

- [C#](CS/BitcoinExponentialProfitStrategy.cs)
- [Python](PY/bitcoin_exponential_profit_strategy.py)
