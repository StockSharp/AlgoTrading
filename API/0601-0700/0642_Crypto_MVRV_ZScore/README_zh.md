# Crypto MVRV ZScore 策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略利用 MVRV Z-Score 概念来检测市场价值与实现价值之间的极端偏离。
当价差 z-score 穿越设定阈值时开仓，并在反向穿越时平仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

外部观测必须显式提供。BTC/TON 机制测试不验证这些序列的经济意义或收益。缺失数据和未来发布数据不能用交易价格代替。

```text
RealizedValueSecurity must explicitly identify a distinct external realized-value series
both input closes must share the same finished UTC candle timestamp; missing pairs are discarded
spread = market.Close - realizedValue.Close
window = last ZScoreCalculationPeriod synchronized spreads
z = (spread - mean(window)) / populationStandardDeviation(window)
zero deviation clears previous z and produces no signal
previousZ <= LongEntryThreshold and z > LongEntryThreshold => long signal
previousZ >= ShortEntryThreshold and z < ShortEntryThreshold => short signal
TradeDirection=null: target +Volume/-Volume; Buy/Sell permits that entry direction
an opposite forbidden-entry signal still closes an existing position
default 252 daily pairs require an external dataset with sufficient history
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Days` |
| `ZScoreCalculationPeriod` | `252` |
| `LongEntryThreshold` | `0.382` |
| `ShortEntryThreshold` | `-0.382` |
| `TradeDirection` | `null` |
| `RealizedValueSecurity` | `null` |
