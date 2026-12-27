# Averaging Down 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当价格突破以EMA为中心的ATR通道时开仓。若价格逆向运行，策略按照阶梯百分比偏移进行加仓（DCA）。当价格回到平均建仓价并达到设定的利润百分比时平仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
L := C > EMA(EmaLength) + ATR(AtrLength)*AtrMultiplier
S := C < EMA(EmaLength) - ATR(AtrLength)*AtrMultiplier
X_L := C >= E*(1+TpPercent/100)
X_S := C <= E*(1-TpPercent/100)
DCA_distance[k] := BaseDeviationPercent*StepScale^k/100
DCA_quantity[k] := floor_step(Volume*DcaSizeMultiplier^(k+1))
0 <= k < MaxDcaLevels; anchor := last_actual_fill
initial_quantity := Volume; cooldown_scope := new_cycles
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| EmaLength | 50 |
| AtrLength | 14 |
| AtrMultiplier | 2 |
| TpPercent | 2 |
| CooldownBars | 10 |
| BaseDeviationPercent | 1 |
| StepScale | 1.5 |
| DcaSizeMultiplier | 2 |
| MaxDcaLevels | 3 |

## 源代码

- [C#](CS/AveragingDownStrategy.cs)
- [Python](PY/averaging_down_strategy.py)
