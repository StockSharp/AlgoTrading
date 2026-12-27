# 30分钟蜡烛策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略比较当前30分钟蜡烛的开盘价与前一根蜡烛的收盘价。
当新蜡烛的开盘价高于前收盘价时开多。
若持有多单且下一根蜡烛的开盘价低于前收盘价，则反手做空。
所有仓位会在蜡烛结束前1分钟平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

公布的做空规则要求已有多仓。若在蜡烛结束前准时平仓，下一个向下跳空不会从空仓新开空头。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## 源代码

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
