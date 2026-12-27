# 3x Supertrend 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := SuperTrend_1 changes bearish->bullish && C>ST_1 && C>ST_2 && C>ST_3
S := false
X_L := C<ST_1 && C<ST_2 && C<ST_3
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| AtrPeriod1 | 11 |
| Factor1 | 1 |
| AtrPeriod2 | 12 |
| Factor2 | 2 |
| AtrPeriod3 | 13 |
| Factor3 | 3 |
| CooldownBars | 10 |

## 源代码

- [C#](CS/TripleSupertrendStrategy.cs)
- [Python](PY/triple_supertrend_strategy.py)
