# 三跌三涨策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在连续多根下跌收盘后买入，在连续上涨收盘后平仓。可选的 EMA 过滤器要求价格高于均线才允许入场。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := consecutive_falling_closes>=BuyTrigger && (!IsEmaFilterEnabled || C>EMA(EmaLength))
S := false
X_L := consecutive_rising_closes>=SellTrigger
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| BuyTrigger | 3 |
| SellTrigger | 3 |
| EmaLength | 200 |
| CooldownBars | 12 |
| IsEmaFilterEnabled | true |

## 源代码

- [C#](CS/ThreeDownThreeUpStrategy.cs)
- [Python](PY/three_down_three_up_strategy.py)
