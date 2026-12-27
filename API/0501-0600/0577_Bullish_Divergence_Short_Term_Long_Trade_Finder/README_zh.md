# Bullish Divergence Short-Term Long Trade Finder
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

仅做多的价格/RSI 背离策略。Wilder RSI 分别使用基础周期已完成收盘价和完整 UTC 小时收盘价计算。基础周期必须整除一小时；缺失基础 K 线的小时不会更新过滤器，未完成小时不提供 RSI。

严格低点需要 `PivotLeft` 根左侧邻居和 `PivotRight` 根后续确认 K 线。看涨背离要求价格形成更低低点、低点 RSI 升高、间隔在 `[MinPivotBars, MaxPivotBars]` 内、低点 RSI 低于 `RsiBullConditionMin`、小时 RSI 低于 `RsiHourEntryThreshold`，并且确认收盘价低于前一低点。仅在空仓时买入 `Volume`。

基础 RSI 超过 `SellWhenRsi`，或在相同间隔范围内确认价格更高高点而 RSI 更低时，平掉全部实际多头。`StartProtection` 另在价格比实际成交入场价下降 `StopLossPercent` 时发出市价退出；零关闭止损。枢轴判定只使用确认时已知数据，不将交易回移到极值时刻。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
