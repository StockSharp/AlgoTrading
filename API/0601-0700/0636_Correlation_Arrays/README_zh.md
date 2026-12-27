# 相关性数组策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略计算最多六个品种的滚动相关矩阵。它根据可配置阈值记录相关性水平，帮助评估资产之间的关系。该策略仅用于分析，不执行交易。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

```text
at most 6 distinct securities; default empty selection = strategy.Security
accept only new finished candles for each security
a matrix row requires all selected securities at exactly the same UTC open time
window = last LookbackPeriod complete rows of raw closes (no forward fill)
rho(X,Y) = sum((X-mean(X))*(Y-mean(Y))) / sqrt(sum((X-mean(X))^2)*sum((Y-mean(Y))^2))
constant column or insufficient rows => undefined (null)
levels: rho >= PositiveStrong/Medium/Weak => +3/+2/+1
        rho <= NegativeStrong/Medium/Weak => -3/-2/-1; otherwise 0
publish correlation, signed strength and SnapshotTime; no orders
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 Minutes` |
| `LookbackPeriod` | `100` |
| `PositiveWeak` | `0.3` |
| `PositiveMedium` | `0.5` |
| `PositiveStrong` | `0.7` |
| `NegativeWeak` | `-0.3` |
| `NegativeMedium` | `-0.5` |
| `NegativeStrong` | `-0.7` |
| `Securities` | `[]` |
