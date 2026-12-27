# 高级EMA交叉策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当短期EMA上穿长期EMA时，该策略做多，并通过归一化ATR、ADX趋势强度以及SuperTrend方向过滤信号。止损和止盈根据通过50周期EMA推断的美元强弱自适应调整。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
bull_regime := C>=EMA(RegimeEmaLength)
nATR := 100*ATR(AtrLength)/C
threshold := bull_regime ? BullAtrThreshold : BearAtrThreshold
L := cross_up(EMA(EmaShortLength),EMA(EmaLongLength)) && C>SuperTrend && nATR>threshold
S := false
stop := E*(1-entry_regime_stop_percent/100)
take := E*(1+entry_regime_take_percent/100)
X_L := C<=stop || C>=take || (holding_bars>=MinimumHoldBars && (opposite_EMA_cross || ADX>AdxHighLevel))
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| EmaShortLength | 8 |
| EmaLongLength | 20 |
| AdxPeriod | 14 |
| AdxHighLevel | 20 |
| CooldownBars | 10 |
| AtrLength | 14 |
| SupertrendLength | 10 |
| SupertrendMultiplier | 3 |
| RegimeEmaLength | 50 |
| BullAtrThreshold | 0.1 |
| BearAtrThreshold | 0.2 |
| MinimumHoldBars | 3 |
| BullStopPercent | 1 |
| BullTakePercent | 2 |
| BearStopPercent | 2 |
| BearTakePercent | 3 |

## 源代码

- [C#](CS/AdvancedEmaCrossStrategy.cs)
- [Python](PY/advanced_ema_cross_strategy.py)
