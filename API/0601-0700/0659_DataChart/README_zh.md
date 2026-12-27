# 数据图表策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

收集一定周期内的价格位移样本，并按ATR或百分比归一化，用于散点分析。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

```text
displacement = Close[i] - Close[i-DisplacementPeriod]
Normalization=Percent: sample = 100*(Close[i]/Close[i-DisplacementPeriod]-1)
Normalization=Absolute: sample = displacement/WilderATR(AtrLength)[i]
Absolute denotes ATR multiples, not a raw quote-currency displacement
skip unformed windows, zero price denominators and zero ATR
retain only MaxSamples latest normalized samples in chronological order
SampleCount/GetSample expose scatter-analysis inputs; no orders
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `DisplacementPeriod` | `20` |
| `AtrLength` | `14` |
| `MaxSamples` | `500` |
| `Normalization` | `UnitTypes.Percent` |
