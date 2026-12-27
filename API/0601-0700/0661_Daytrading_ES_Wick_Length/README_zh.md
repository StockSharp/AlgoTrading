# 日内交易ES影线长度策略
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当K线的上下影线总长度超过其加上偏移量的移动平均值时，该策略建立多头仓位，并在持有固定数量的K线后退出。

此表是 C# 与 Python 共用的可执行参数契约。保留已公布的数值默认值；原说明未给出的值是明确的实现选择。以下规则明确有歧义的计算和执行时机。

## 计算与执行规则

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

```text
W = max(0,High-max(Open,Close)) + max(0,min(Open,Close)-Low)
window = PREVIOUS MaLength finished candles, excluding the signal candle
MaType=VolumeWeighted: average = sum(W*Volume)/sum(Volume)
MaType=Simple or all volumes zero: average = arithmetic mean(W)
flat and W > average + MaOffset*Security.PriceStep => buy Volume
close the actual remaining long after exactly HoldPeriods subsequent finished candles
no short or independent price stop
```

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `MaType` | `"VolumeWeighted"` |
| `MaOffset` | `10` |
| `HoldPeriods` | `18` |
