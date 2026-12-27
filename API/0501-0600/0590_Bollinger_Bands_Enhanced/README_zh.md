# Bollinger Bands Enhanced Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

只做多，信号整根 K 线须高于 `EMA(EmaPeriod)`：low 严格高于 EMA，且不高于布林下轨。带为包含当前值的 `SMA(close, BollingerPeriod) ± BollingerMultiplier × 总体标准差`。

入场信号冻结 `AtrPeriod` Wilder ATR。实际平均入场价下方 `StopAtr × ATR` 为止损，上方 `TrailAtr × ATR` 为激活价。后续完成 K 线 low 触及止损则全平。某根 high 达到激活价后，随后 K 线收盘严格低于当前 SMA 中轨也可退出。激活从下一根生效，不追溯当前根；止损优先。两种退出均在 K 线完成后发市价单；激活价不是止盈单或 ATR 跟踪止损。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

