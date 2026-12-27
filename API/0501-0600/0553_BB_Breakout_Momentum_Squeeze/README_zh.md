# BB Breakout Momentum Squeeze 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

BB Breakout Momentum Squeeze 策略将布林带突破振荡器与波动率挤压过滤器结合。当布林带突破肯特纳通道时被视为挤压结束，可能出现波动扩张。若在此阶段多头振荡器突破阈值则做多，空头振荡器突破阈值则做空。退出基于 ATR 带和风险回报目标。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
bull := 100*SMA(max(C-BB.upper,0))/SMA(abs(C-BB.upper))
bear := 100*SMA(max(BB.lower-C,0))/SMA(abs(BB.lower-C))
squeeze_off := squeeze_BB.upper>KC.upper || squeeze_BB.lower<KC.lower
KC := EMA(C,SqueezeLength) +/- ATR(SqueezeLength)*KcMultiplier
L/S := position=0 && squeeze_off && cross_up(bull/bear,Threshold)
long_stop := SMA(C-ATR*AtrMultiplier,3)[entry]
short_stop := SMA(C+ATR*AtrMultiplier,3)[entry]
take := E +/- abs(E-stop)*RrRatio
stop_or_take => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 5 min |
| BbLength | 14 |
| BbMultiplier | 1.0 |
| Threshold | 50 |
| SqueezeLength | 20 |
| SqueezeBbMultiplier | 2.0 |
| KcMultiplier | 2.0 |
| AtrLength | 30 |
| AtrMultiplier | 1.4 |
| RrRatio | 1.5 |

## 源代码

- [C#](CS/BbBreakoutMomentumSqueezeStrategy.cs)
- [Python](PY/bb_breakout_momentum_squeeze_strategy.py)
