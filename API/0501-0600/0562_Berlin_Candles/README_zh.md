# Berlin Candles 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略使用基于平滑 Heikin Ashi 值的 Berlin 自定义蜡烛。当看涨的 Berlin 蜡烛收盘价高于 Donchian 基线时做多；当看跌的 Berlin 蜡烛收盘价低于基线时做空。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
HA_C := (O+H+L+C)/4
HA_O := (previous_HA_O+previous_HA_C)/2
body := EMA(HA_C,Smoothing)-EMA(HA_O,Smoothing)
baseline := (highest(H,BaselinePeriod)+lowest(L,BaselinePeriod))/2
L := body>0 && smoothed_HA_C>baseline
S := body<0 && smoothed_HA_C<baseline
opposite_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| Smoothing | 1 |
| BaselinePeriod | 26 |
| CandleType | 5 min |

## 源代码

- [C#](CS/BerlinCandlesStrategy.cs)
- [Python](PY/berlin_candles_strategy.py)
