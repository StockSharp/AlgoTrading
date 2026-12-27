# DCA 策略 2
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在指定年份范围内，当一个绿色 Heikin Ashi 蜡烛跟随一个红色蜡烛时买入。当 RSI 跌破阈值或到达结束年份时，按比例平仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

```text
HAclose = (Open+High+Low+Close)/4
first HAopen = (Open+Close)/2; next HAopen = (previousHAopen+previousHAclose)/2
after WilderRSI(Close,RsiLength) forms, red HA -> green HA adds Volume
StartYear <= current UTC decision year <= EndYear gates entries
held long and previousRSI >= ExitRsi and RSI < ExitRsi => reduce by ExitPercent
reduction = floor(actualPosition*ExitPercent/100/VolumeStep)*VolumeStep
at first decision year > EndYear reduce once by ExitPercent, then stop all activity
ExitPercent < 100 can intentionally leave a residual long after the end year
skip reductions below minimum volume; never short
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `StartYear` | `2021` |
| `EndYear` | `9999` |
| `ExitPercent` | `50` |
| `ExitRsi` | `70` |
| `RsiLength` | `14` |
