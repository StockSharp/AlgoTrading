# AO/AC 交易区策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略基于 “AO/AC Trading Zones” 概念。它结合 Awesome Oscillator (AO)、Acceleration/Deceleration (AC) 以及威廉姆斯分形，在动能加速并突破齿线后逐步加仓多头。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
AO := SMA((H+L)/2,AoFastLength)-SMA((H+L)/2,AoSlowLength)
AC := AO-SMA(AO,AcLength)
green := C>shifted_SMMA_teeth && C>EMA(EmaLength) && AO>AO[-1] && AC>AC[-1]
consecutive_green>=2 && layers<MaxPyramids => target=position+Volume
MaxPyramids<=5
confirmed_lower_fractal_high && confirmed_lower_fractal_low => target=0
fifth_consecutive_green => stop=max(previous_stop,current_low)
C<stop => target=0
fractal_confirmation := FractalLength left_bars + FractalLength right_bars
cooldown_scope := new_cycles
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| EmaLength | 50 |
| CooldownBars | 350 |
| CandleType | 1 min |
| TeethLength | 8 |
| TeethShift | 5 |
| AoFastLength | 5 |
| AoSlowLength | 34 |
| AcLength | 5 |
| FractalLength | 2 |
| MaxPyramids | 5 |

## 源代码

- [C#](CS/AoAcTradingZonesStrategy.cs)
- [Python](PY/ao_ac_trading_zones_strategy.py)
