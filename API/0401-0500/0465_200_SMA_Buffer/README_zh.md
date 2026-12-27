# 200 SMA Buffer 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

200 SMA Buffer 策略利用价格与长期简单移动平均线之间的距离。当收盘价上穿 SMA 一定百分比时买入，当价格跌破 SMA 指定百分比时退出。该方法试图在长期趋势中保留一个缓冲区。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := C > SMA(SmaLength)*(1+EntryPercent/100)
S := false
X_L := C < SMA(SmaLength)*(1-ExitPercent/100)
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| SmaLength | 200 |
| EntryPercent | 5 |
| ExitPercent | 3 |
| CooldownBars | 10 |

## 源代码

- [C#](CS/SmaBufferStrategy.cs)
- [Python](PY/sma_buffer_strategy.py)
