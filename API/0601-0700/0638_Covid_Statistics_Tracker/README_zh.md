# Covid Statistics Tracker Strategy 策略 (中文)
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该文档的中文版本尚未完整，详细说明请参阅英文版 [README.md](README.md)。

该策略根据确诊病例增长率进行交易。
增长加速时做空，增长放缓时做多。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

外部观测必须显式提供。BTC/TON 机制测试不验证这些序列的经济意义或收益。缺失数据和未来发布数据不能用交易价格代替。

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
