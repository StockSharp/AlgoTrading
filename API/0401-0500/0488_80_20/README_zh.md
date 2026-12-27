# 80-20 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略寻找收盘价位于蜡烛区间顶部或底部20%的形态。若收盘价接近最高价且开盘价接近最低价，则产生看多信号；若开盘价接近最高价且收盘价接近最低价，则产生看空信号。该方法旨在捕捉价格从极端位置快速反转。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := O<=L+(H-L)*RangePercent && C>=H-(H-L)*RangePercent
S := O>=H-(H-L)*RangePercent && C<=L+(H-L)*RangePercent
H=L => no_signal
opposite_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| RangePercent | 0.2 |
| CooldownBars | 10 |

## 源代码

- [C#](CS/EightyTwentyStrategy.cs)
- [Python](PY/eighty_twenty_strategy.py)
