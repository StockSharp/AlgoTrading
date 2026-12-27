# D-BoT Alpha Short SMA 和 RSI 策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当 RSI 向上穿过设定阈值且价格低于简单移动平均线时做空。追踪止损跟随新的低点，当 RSI 达到止损或止盈水平时平仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

RSI 使用 Wilder 平滑。手动跟踪退出使用完成收盘价，并在 K 线结束后提交市价单；其执行时间和成交价与盘中止损不同。

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close < S => target -Volume
lowClose = min(actualEntryFill, subsequent finished closes)
held short: R >= StopRsi OR R <= TakeProfitRsi OR Close >= lowClose*(1+TrailPercent/100) => target 0
the trailing level follows finished closes; this is a market exit after bar completion
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `80` |
| `TakeProfitRsi` | `30` |
| `TrailPercent` | `1` |
