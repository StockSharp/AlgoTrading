# 偏差比率策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

偏差比率策略基于价格相对长期移动平均线的偏离进行突破交易。策略同时比较收盘价与指数移动平均线（EMA）和简单移动平均线（SMA）。当价格高于EMA一定比例时做多，当价格低于SMA相同比例时做空。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := C/EMA(MaPeriod)>=1+BiasThreshold
S := C/SMA(MaPeriod)<=1-BiasThreshold
BiasThreshold := raw_ratio
opposite_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| MaPeriod | 200 |
| BiasThreshold | 0.025 |

## 源代码

- [C#](CS/BiasRatioStrategy.cs)
- [Python](PY/bias_ratio_strategy.py)
