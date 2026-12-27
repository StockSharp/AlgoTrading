# 向后N根K线策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

AnchorTime 必须使用 UTC；DateTime.MinValue 表示策略启动时间。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
anchor := AnchorTime=DateTime.MinValue ? startup_UTC : AnchorTime
inside := OpenTime in [anchor-BarCount*CandleType,anchor]
target := inside ? Volume : 0
!inside => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| BarCount | 50 |
| AnchorTime | DateTime.MinValue |

## 源代码

- [C#](CS/BackwardNumberOfBarsStrategy.cs)
- [Python](PY/backward_number_of_bars_strategy.py)
