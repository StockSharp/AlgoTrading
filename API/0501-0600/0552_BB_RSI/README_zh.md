# BB + RSI 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当价格收在布林带下轨下方且 RSI 低于买入水平时开多。RSI 高于退出水平或价格从峰值回落指定的百分比时平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := C<BB.lower && RSI<RsiBuyLevel
S := false
X_L := RSI>RsiExitLevel || C<=peak_close*(1-TrailingStep/100)
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 5 min |
| BbPeriod | 20 |
| BbDeviation | 1.5 |
| RsiPeriod | 13 |
| RsiBuyLevel | 48 |
| RsiExitLevel | 52 |
| TrailingStep | 2 |

## 源代码

- [C#](CS/BbRsiStrategy.cs)
- [Python](PY/bb_rsi_strategy.py)
