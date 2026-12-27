# 加密波动率与比特币相关性
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当 VIXFix 和 BVOL7D 指数同时上升且价格位于 EMA 之上时，本策略做多比特币。当价格跌破 EMA 时平仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

外部观测必须显式提供。BTC/TON 机制测试不验证这些序列的经济意义或收益。缺失数据和未来发布数据不能用交易价格代替。

```text
VolatilitySecurity must explicitly supply BVOL7D (or the declared external volatility series)
both securities must have finished candles at exactly the same UTC timestamp
VIXFix = 100*(highest(market.Close,VixFixLength)-market.Low)/highest(market.Close,VixFixLength)
E = EMA(market.Close,EmaLength), seeded by SMA
flat and VIXFix > previousVIXFix and external.Close > previousExternalClose and market.Close > E => target +Volume
held long and market.Close < E => target 0
no short entry; no implicit price substitute for the external index
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `VixFixLength` | `22` |
| `EmaLength` | `50` |
| `VolatilitySecurity` | `null` |
