# Bober XM Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Keltner 中线为 `EMA(close, EmaPeriod)`，边界为 `center ± KeltnerMultiplier × WilderATR(AtrPeriod)`。所有窗口必须就绪，包括两阶段 Wilder ADX。ADX 严格高于 `AdxThreshold` 时，收盘价同时高于上轨及 `WMA(WmaPeriod)`，目标为 `+Volume`；同时低于下轨及 WMA，目标为 `−Volume`。

OBV 在收盘上涨时加成交量、下跌时减成交量、不变时保持；其 `ObvMaPeriod` 简单均线包含当前值。ADX 仍高于阈值时，多头在 OBV 低于均线时全部平仓，空头在高于均线时全部平仓。退出优先于新方向。原生 `StopLossPercent` 以实际入场成交为基准并用市价退出；零关闭止损。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |

