# Bollinger Bands + RSI Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

只做多，结合包含当前 K 线的布林带（`SMA(close, BollingerLength) ± BollingerMultiplier × 总体标准差`）和 `RsiLength` Wilder RSI。空仓时收盘严格低于下轨且 RSI 严格低于 `Oversold`，买入 `Volume`。

RSI 上穿 `RsiExitLevel`（前值不高于、当前严格高于），或收盘严格高于上轨且 RSI 严格高于 `Overbought`，则全仓退出。无卖空或保护止损。原先未指定的 RSI 阈值明确为 30/70，退出阈值 50，均可配置。信号在 K 线完成后发市价单。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
