# Alligator + MA 趋势捕捉策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略将比尔·威廉姆斯的鳄鱼指标与200周期EMA趋势过滤器结合。当价格位于趋势线之上且鳄鱼线（唇线、齿线、颚线）向上排列时开多；当价格位于趋势线之下且鳄鱼线向下排列时开空。出现相反排列时平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
median := (H+L)/2
jaw/teeth/lips := shifted_SMMA(median, respective_length, respective_shift)
L := lips>teeth>jaw && C>EMA(TrendlineLength)
S := lips<teeth<jaw && C<EMA(TrendlineLength)
X_L := lips<teeth<jaw
X_S := lips>teeth>jaw
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| JawLength | 13 |
| TeethLength | 8 |
| LipsLength | 5 |
| TrendlineLength | 200 |
| CandleType | 30 min |
| CooldownBars | 30 |
| JawShift | 8 |
| TeethShift | 5 |
| LipsShift | 3 |

## 源代码

- [C#](CS/AlligatorMaTrendCatcherStrategy.cs)
- [Python](PY/alligator_ma_trend_catcher_strategy.py)
