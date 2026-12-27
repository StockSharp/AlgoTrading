# BullBear Volume Percentile TP
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Bull/Bear 力量为 `high + low − 2 × EMA(close)`。EMA 就绪后，使用包含当前值的 `ZLength` 个力量样本计算均值和总体标准差。Z 分数严格向上穿越 `ZThreshold` 时目标为 `+Volume`，向下穿越 `−ZThreshold` 时为 `−Volume`。反向入场会反转整个实际成交仓位。多头在向下穿越零时平仓，空头在向上穿越零时平仓。

价格和成交量百分位采用包含当前值的排名 `count(value ≤ current) / PercentileLength`。入场时固定 `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)`；多头 `priceFactor = 1 − priceRank`，空头为 `priceRank`。同时固定三个距离 `ATR × factor × Target1/2/3`，从实际成交加权均价计算目标。

三个目标累计平掉初始成交量的三分之一、三分之二及全部。剩余数量按数量步长向下取整。所有窗口就绪后才允许入场；力量标准差为零或成交量不可用时不新开仓。已有止盈无需新的穿越仍然有效。信号及止盈按已完成 K 线收盘价判断，不设置独立止损。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `EmaLength` | `21` |
| `ZLength` | `252` |
| `ZThreshold` | `1.618` |
| `AtrLength` | `20` |
| `VolumeLength` | `100` |
| `PercentileLength` | `100` |
| `Target1` | `1.618` |
| `Target2` | `2.382` |
| `Target3` | `3.618` |
| `CandleType` | `00:01:00` |
