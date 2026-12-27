# DCA 策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略以固定的报价资产金额定期买入，可以按指定星期几或每隔固定数量的K线执行。到达结束日期后可选择平掉所有仓位。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

预算假定证券以预算货币报价。数量按证券步长向下取整并检查限额。市价成交可能改变实际金额。短期历史或不可达到的获利阈值不能证明默认退出行为。

```text
dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
UseDayOfWeek=false: buy after every EveryXCandles eligible online finished candles
UseDayOfWeek=true: buy at most once on each selected UTC weekday date
quantity = floor(min(CapitalToInvest/Close,MaxVolume)/VolumeStep)*VolumeStep
skip quantities below MinVolume; decimal arithmetic preserves exact step multiples
each order adds to the actual held long; no shorts or EMA signal
at/after EndDate stop buying
CloseAllOnLastCandle=true liquidates the actual remaining long once at/after EndDate
false leaves the accumulated holding; no forced test-end liquidation
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 Minutes` |
| `CapitalToInvest` | `200` |
| `StartDate` | `DateTime.MinValue` |
| `EndDate` | `DateTime.MaxValue` |
| `CloseAllOnLastCandle` | `false` |
| `UseDayOfWeek` | `false` |
| `DayOfWeek` | `DayOfWeek.Wednesday` |
| `EveryXCandles` | `72` |
