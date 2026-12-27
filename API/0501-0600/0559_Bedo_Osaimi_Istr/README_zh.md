# Bedo Osaimi Istr 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

这是一个简单的趋势策略，比对收盘价和开盘价的移动平均线。当收盘价的移动平均线上穿开盘价的移动平均线时开多头；出现相反交叉时反向操作。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := cross_up(SMA(C,MaLength),SMA(O,MaLength))
S := cross_down(SMA(C,MaLength),SMA(O,MaLength))
opposite_signal => reverse_full_position
forced_initial_order := false; hidden_percentage_protection := false
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 5 min |
| MaLength | 20 |

## 源代码

- [C#](CS/BedoOsaimiIstrStrategy.cs)
- [Python](PY/bedo_osaimi_istr_strategy.py)
