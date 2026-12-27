# 基于ATR的趋势线

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略从枢轴点构建基于ATR的趋势线，并在价格突破时开仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
pivot_confirmation := PivotLength left_bars + PivotLength right_bars
slope := ATR[pivot]*AtrPercent/LookbackLength
resistance[t] := pivot_high-slope*(t-pivot_index)
support[t] := pivot_low+slope*(t-pivot_index)
L := cross_up(C,resistance) && t>confirmation_bar
S := cross_down(C,support) && t>confirmation_bar
opposite_breakout => reverse_full_position
IsWicksEnabled=false => pivot_extremes=max/min(O,C)
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| LookbackLength | 30 |
| AtrPercent | 1 |
| CooldownBars | 350 |
| IsWicksEnabled | true |
| PivotLength | 3 |

## 源代码

- [C#](CS/AtrBasedTrendlinesStrategy.cs)
- [Python](PY/atr_based_trendlines_strategy.py)
