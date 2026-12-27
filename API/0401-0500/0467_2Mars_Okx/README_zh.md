# 2Mars OKX 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略结合移动平均线交叉与 SuperTrend 过滤。布林带用于设定获利目标，ATR 止损限制风险。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := cross_up(EMA(SignalLength),EMA(BasisLength)) && C>SuperTrend
S := cross_down(EMA(SignalLength),EMA(BasisLength)) && C<SuperTrend
X_L := H>=BB.upper || C<=E-entry_ATR*StopAtrMultiplier
X_S := L<=BB.lower || C>=E+entry_ATR*StopAtrMultiplier
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| BasisLength | 30 |
| SignalLength | 20 |
| SupertrendPeriod | 20 |
| SupertrendMultiplier | 4 |
| BbLength | 30 |
| BbWidth | 3 |
| CooldownBars | 10 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |

## 源代码

- [C#](CS/TwoMarsOkxStrategy.cs)
- [Python](PY/two_mars_okx_strategy.py)
