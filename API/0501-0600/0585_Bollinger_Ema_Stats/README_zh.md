# Bollinger EMA Stats Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

两组布林带共用 `BollingerLength` 根收盘价的 SMA 和总体标准差，包含当前 K 线。空仓时，低于 `mean − EntryMultiplier × sd` 买入，高于 `mean + EntryMultiplier × sd` 卖出。`StopMultiplier` 必须大于入场倍数；入场收盘价若已越过更宽的止损轨则跳过。

入场信号时固定相应外轨止损价。后续已完成 K 线中，多头在最低价触及止损或收盘价达到当前 `EmaPeriod` EMA 时全部平仓；空头使用最高价和相反的 EMA 不等式。止损不会随之后的布林带放宽。极值在 K 线完成后检查，然后发出市价退出；EMA 目标随已完成收盘价更新。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
