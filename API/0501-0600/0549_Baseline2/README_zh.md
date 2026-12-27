# Baseline2 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当价格触及近期支撑且快 EMA 高于慢 EMA 且 RSI > 50 时做多；当价格触及阻力且快 EMA 低于慢 EMA 且 RSI < 45 时做空。成交量需高于平均值，ADX 高于 15。退出基于 ATR 的止损和止盈。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
support/resistance := min(L)/max(H) of prior SupportLength candles
filter := V>SMA(V,VolumeLength) && ADX(AdxLength)>15
L := filter && L<=support && fast_EMA>slow_EMA && RSI>50
S := filter && H>=resistance && fast_EMA<slow_EMA && RSI<45
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| FastEmaLength | 9 |
| SlowEmaLength | 21 |
| RsiLength | 14 |
| CooldownBars | 350 |
| CandleType | 1 min |
| SupportLength | 20 |
| VolumeLength | 20 |
| AdxLength | 14 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |
| TakeAtrMultiplier | 3 |

## 源代码

- [C#](CS/Baseline2Strategy.cs)
- [Python](PY/baseline2_strategy.py)
