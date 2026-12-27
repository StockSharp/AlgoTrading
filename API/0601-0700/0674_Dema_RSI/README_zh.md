# Dema RSI 策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略交易双指数移动平均线的 RSI 与其平滑值的交叉。RSI 上穿平滑线时开多，下穿时开空。持仓可通过止盈、追踪止损和可选的交易时段过滤来保护。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

原生保护基于实际成交并在价格更新时检查。入场过滤器不阻止保护退出。零值关闭对应可选保护。

```text
EMA1 = EMA(Close,MaLength); only formed EMA1 values enter EMA2 = EMA(EMA1,MaLength)
DEMA = 2*EMA1-EMA2; only formed EMA2 values enter WilderRSI(DEMA,RsiLength)
only formed, nonempty RSI values enter S = SMA(RSI,RsiSmoothingLength)
previousRSI <= previousS and RSI > S and Position <= 0 => target +Volume
previousRSI >= previousS and RSI < S and Position >= 0 => target -Volume
UseSession=true gates entries by current UTC decision time in [SessionStart,SessionEnd)
overnight sessions wrap midnight; equal start/end means unrestricted
TakeProfitPoints/TrailStopPoints are minimum-price ticks; zero disables that protection leg
enabled native market protection uses actual fills and can exit outside the entry session
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `RsiLength` | `14` |
| `RsiSmoothingLength` | `5` |
| `TakeProfitPoints` | `0` |
| `TrailStopPoints` | `0` |
| `UseSession` | `false` |
| `SessionStart` | `TimeSpan.FromHours(9)` |
| `SessionEnd` | `TimeSpan.FromHours(17)` |
