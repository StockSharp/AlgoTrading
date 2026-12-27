# 状态感知均线交叉策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略根据基准EMA的斜率和价格位置切换不同的快慢均线组合。当选择的快线向上穿越慢线时开多头仓位，反向穿越时平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
rising := base_EMA[t]>base_EMA[t-SlopeLookback]
above := C>=base_EMA[t]
pair := (rising,above) selects {trend,retrace,counter,bear}_EMA_pair
L := cross_up(selected_fast,selected_slow)
S := false
X_L := cross_down(selected_fast,selected_slow)
previous_and_current_values := same_selected_pair
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

SlopeLookback 将基准 EMA 斜率与当前价格位置分开；单根 EMA 斜率无法产生全部四种状态。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| FastLength | 15 |
| SlowLength | 45 |
| CooldownBars | 350 |
| BaseLength | 100 |
| RetraceFastLength | 10 |
| RetraceSlowLength | 30 |
| CounterFastLength | 20 |
| CounterSlowLength | 60 |
| BearFastLength | 30 |
| BearSlowLength | 90 |
| SlopeLookback | 5 |

## 源代码

- [C#](CS/StateAwareMaCrossStrategy.cs)
- [Python](PY/state_aware_ma_cross_strategy.py)
