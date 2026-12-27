# AI Volume策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

AI Volume策略寻找成交量的突然放大。当当前成交量超过其EMA乘以设定的倍数，价格位于50期EMA之上/下并且K线颜色一致时，在该方向开仓。每笔交易在固定数量的K线后平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
spike := V>EMA(V,VolumeEmaLength)*VolumeMultiplier
L := position=0 && spike && C>EMA(PriceEmaLength) && C>O
S := position=0 && spike && C<EMA(PriceEmaLength) && C<O
observed_holding_bars>=ExitBars => target=0
opposite_entry_signal_during_holding => hold
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| PriceEmaLength | 50 |
| VolumeEmaLength | 20 |
| VolumeMultiplier | 2 |
| ExitBars | 5 |
| CooldownBars | 15 |

## 源代码

- [C#](CS/AiVolumeStrategy.cs)
- [Python](PY/ai_volume_strategy.py)
