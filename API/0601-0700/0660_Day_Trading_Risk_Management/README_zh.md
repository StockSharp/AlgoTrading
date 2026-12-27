# 日内交易策略（含风险管理）
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在快速 EMA 上穿慢速 EMA 且 RSI 低于超买水平时做多，在快速 EMA 下穿慢速 EMA 且 RSI 高于超卖水平时做空。风险管理通过固定百分比的止盈和止损实现。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

原生保护基于实际成交并在价格更新时检查。入场过滤器不阻止保护退出。零值关闭对应可选保护。

```text
F = EMA(Close,FastEmaPeriod); S = EMA(Close,SlowEmaPeriod); R = WilderRSI(Close,RsiLength)
previousF <= previousS and F > S and R < RsiOverbought and Position <= 0 => target +Volume
previousF >= previousS and F < S and R > RsiOversold and Position >= 0 => target -Volume
no RSI confirmation => no entry
native TakeProfitPercent and StopLossPercent protect actual filled entries on price updates
protection is fixed percentage distance, without trailing
reversals order Volume + abs(actual opposing Position)
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `FastEmaPeriod` | `20` |
| `SlowEmaPeriod` | `50` |
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `TakeProfitPercent` | `2` |
| `StopLossPercent` | `1` |
