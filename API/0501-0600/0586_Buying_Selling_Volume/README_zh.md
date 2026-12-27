# Buying Selling Volume Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

买卖量由 OHLC 估算：`buy = volume × (close − low) / (high − low)`，`sell = volume − buy`；零范围时各占一半。压力为 `abs(buy − sell)`，上限为包含当前值的 `Length` SMA 加 `StdDev` 倍总体标准差。周 VWAP 用成交量加权 `(high + low + close) / 3`，每周一 UTC 00:00 重置。压力严格超过上限、买量占优且收盘高于 VWAP，目标 `+Volume`；卖量占优且收盘低于 VWAP，目标 `−Volume`，可全量反转。

入场时冻结 Wilder ATR，风险价位以实际平均成交价计算。`ProfitTargetLong`、`StopLossLong`、`ProfitTargetShort`、`StopLossShort` 均为 ATR 百分比：100 等于一个 ATR，并非价格的 100%。后续完成 K 线以 high/low 检查固定价位，同时触及时止损优先，再发市价单全平。这是估算量及收盘后退出，并非主动买卖成交数据或盘中保护单。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
