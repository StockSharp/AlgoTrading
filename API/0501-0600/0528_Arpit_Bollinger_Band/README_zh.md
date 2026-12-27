# Arpit Bollinger Band 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

布林带突破策略。监控两根K线前收盘价是否突破布林带，若当前价格突破该K线的极值则入场。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
BB := EMA(C,BollingerLength) +/- population_std*BollingerMultiplier
L := position=0 && C[-2]<BB.lower[-2] && H>H[-2]
S := position=0 && C[-2]>BB.upper[-2] && L<L[-2]
buffer := entry_candle_range*StopBufferPercent/100
long_stop := entry_low-buffer; short_stop := entry_high+buffer
take := E +/- abs(E-stop)*RewardRatio
stop_or_take => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 1 min |
| BollingerLength | 20 |
| BollingerMultiplier | 1.5 |
| CooldownBars | 350 |
| StopBufferPercent | 5 |
| RewardRatio | 2 |

## 源代码

- [C#](CS/ArpitBollingerBandStrategy.cs)
- [Python](PY/arpit_bollinger_band_strategy.py)
