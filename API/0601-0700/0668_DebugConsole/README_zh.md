# Debug Console 策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

诊断控制台，保留有界消息历史并将策略消息写入日志。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

```text
WriteMessage(text) writes to the strategy log and appends to retained console history
retain only the latest MaxMessages messages; dropping old history does not suppress log output
Evaluate(finished candle) writes UTC timestamp, state and OHLC once
IsIntrabarEnabled=false: active candles are ignored
IsIntrabarEnabled=true: active candle updates are logged too
duplicate or older finished candles are ignored
MessageCount/GetMessage expose retained history; reset clears it; no orders
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaxMessages` | `100` |
| `IsIntrabarEnabled` | `false` |

