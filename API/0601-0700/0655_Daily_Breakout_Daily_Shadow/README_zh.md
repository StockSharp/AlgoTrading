# 日线突破与影线策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略使用最近两根日线，捕捉日内开盘的突破信号，并在新的一天开始时关闭任何持仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

```text
CandleType must be one UTC day; only completed daily candles enter the calculation
on completion of day D (start of next UTC day), first liquidate any previous position
bodyHigh/Low = max/min(Open,Close) of day D-1
day D Open < bodyHigh and day D Close > bodyHigh => open +Volume
day D Open > bodyLow and day D Close < bodyLow => open -Volume
otherwise remain flat
a new entry waits for the full exit fill; even a same-side daily signal closes then reopens
the final position awaits the next daily boundary, not an artificial test-end close
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Days` |
