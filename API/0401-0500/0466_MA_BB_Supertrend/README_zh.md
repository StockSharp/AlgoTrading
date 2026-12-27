# MA + BB + SuperTrend 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略将移动平均线交叉与 SuperTrend 确认结合，并使用布林带作为退出信号。
当信号均线向上穿越基准均线且价格位于 SuperTrend 之上时做多；
当信号均线向下穿越且价格位于 SuperTrend 之下时做空。
当价格触及相反布林带或突破 SuperTrend 线时平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
slow_length := round_away(FastMaLength*MaRatio)
L := cross_up(SMA(FastMaLength),SMA(slow_length)) && C>SuperTrend
S := cross_down(SMA(FastMaLength),SMA(slow_length)) && C<SuperTrend
X_L := H>=BB.upper || SuperTrend=bearish
X_S := L<=BB.lower || SuperTrend=bullish
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| FastMaLength | 89 |
| BbLength | 30 |
| SupertrendPeriod | 20 |
| SupertrendFactor | 4 |
| CooldownBars | 10 |
| MaRatio | 1.08 |
| BbWidth | 3 |

## 源代码

- [C#](CS/MaBbSupertrendStrategy.cs)
- [Python](PY/ma_bb_supertrend_strategy.py)
