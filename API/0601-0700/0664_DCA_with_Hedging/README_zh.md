# 带对冲的DCA策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在连续三根K线收于EMA之上时做多，在连续三根K线收于EMA之下时做空。当价格相对最后一次进场反向移动到设定的百分比时，加码建仓。价格相对平均入场价达到设定百分比时平仓。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

```text
E = EMA(Close,EmaLength); count consecutive finished closes strictly above/below E
flat and at least 3 above => buy InitialPositionSize
flat and at least 3 below => sell InitialPositionSize
held long and Close <= latestActualEntryFill*(1-DcaIntervalPercent/100) => add InitialPositionSize
held short and Close >= latestActualEntryFill*(1+DcaIntervalPercent/100) => add a short InitialPositionSize
long Close >= weightedActualEntry*(1+TakeProfitPercent/100) => full close
short Close <= weightedActualEntry*(1-TakeProfitPercent/100) => full close
profit exit has priority over additions
this strategy uses one net position, in either direction; it does not open simultaneous independent hedged books
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `EmaLength` | `50` |
| `DcaIntervalPercent` | `2` |
| `TakeProfitPercent` | `2` |
| `InitialPositionSize` | `1` |

