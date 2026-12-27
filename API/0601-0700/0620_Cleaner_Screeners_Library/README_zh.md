# Cleaner Screeners 库

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

筛选器分别计算每个所选证券的 RSI，发布方向及强度评级。支持一至七个证券，不创建交易订单。

## 计算与执行规则

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
