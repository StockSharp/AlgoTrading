# EMA MACD RSI 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略结合 EMA 趋势过滤、MACD 交叉和 RSI 水平。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
MACD := EMA(C,12)-EMA(C,26); signal := EMA(MACD,9)
L := EMA(FastEmaLength)>EMA(SlowEmaLength) && cross_up(MACD,signal) && RsiBuyLevel<RSI(RsiLength)<70
S := EMA(FastEmaLength)<EMA(SlowEmaLength) && cross_down(MACD,signal) && 30<RSI(RsiLength)<RsiSellLevel
opposite_signal => reverse_full_position
opposite_signal && entry_cooldown => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 5 min |
| FastEmaLength | 50 |
| SlowEmaLength | 200 |
| RsiLength | 14 |
| RsiBuyLevel | 45 |
| RsiSellLevel | 55 |
| CooldownBars | 10 |

## 源代码

- [C#](CS/EmaMacdRsiStrategy.cs)
- [Python](PY/ema_macd_rsi_strategy.py)
