# ALMA 优化策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略将 ALMA、长期 EMA、ADX、RSI 与布林带结合，并以 ATR 过滤波动性。开仓后根据 ATR 倍数设置止损和止盈，并可选按时间退出。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
volatility := ATR(AtrLength)/C>MinimumAtr
ALMA := Gaussian_weighted_average(oldest_to_newest,AlmaLength,offset=0.65,sigma=6)
L := volatility && C>EMA(EmaLength) && C>ALMA && RSI>30 && ADX>AdxLevel && C<BB.upper
S := volatility && cross_down(C,EMA(FastEmaLength))
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
ExitBars>0 && holding_bars>=ExitBars => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

ALMA 权重按最旧至最新价格排列。MinimumAtr 为 ATR/价格；0.005 表示 0.5%。

## 默认参数

| 参数 | 默认值 |
|---|---|
| AlmaLength | 9 |
| EmaLength | 72 |
| CooldownBars | 7 |
| CandleType | 5 min |
| FastEmaLength | 20 |
| AtrLength | 14 |
| AdxLength | 10 |
| RsiLength | 14 |
| BbLength | 20 |
| BbMultiplier | 3 |
| MinimumAtr | 0.005 |
| AdxLevel | 30 |
| StopAtrMultiplier | 5 |
| TakeAtrMultiplier | 4 |
| ExitBars | 0 |

## 源代码

- [C#](CS/AlmaOptimizedStrategy.cs)
- [Python](PY/alma_optimized_strategy.py)
