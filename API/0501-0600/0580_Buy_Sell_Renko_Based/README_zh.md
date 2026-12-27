# Buy Sell Renko Based
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

从基础周期已完成收盘价构建 Renko 砖。当前区间砖块大小使用 **上一根已就绪的 Wilder ATR**，避免使用当前 K 线尚未知晓的波幅。第一个符合条件的收盘价建立锚点，价格未走满一砖前不交易。

延续方向需从上次 Renko 收盘价移动完整一砖；已建立方向的反转需要两砖，随后完整砖从反转位置继续。大的基础价格移动可以生成多砖，并以常数时间计算。砖大小在基础区间之间更新，不足一砖的距离不改变方向。

完成的上涨砖以 `+Volume` 为目标，下跌砖以 `−Volume` 为目标。反向时交易目标与实际成交仓位的完整差额。仅凭原始 K 线颜色不能入场或反转。没有止盈或保护性止损订单；相反的已完成 Renko 信号会平仓并反转。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `AtrLength` | `10` |
| `CandleType` | `00:01:00` |
