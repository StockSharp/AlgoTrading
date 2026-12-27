# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

这是不交易的成交量可视化模块。AcceptCandle 只接收新的已完成蜡烛，忽略活动、重复与过期蜡烛；拒绝负成交量与最高价低于最低价。GetBoxes 返回最近 VolumePeriod 根在 1000×600 画布上的 x、y、宽、高及 sign(close-open)。价格范围为零时 y=300、高度=0；空窗口无矩形且均量为零。RenderSvg 输出绿色、红色、灰色矩形的独立 SVG。普通图表订阅绘制价格蜡烛，不会自动显示自定义宽度。重置与克隆从空窗口开始。模块不发送订单。

## 交易规则

```text
N = min(VolumePeriod, count)
W = 1000; H_svg = 600
V_sum = Σ(Vᵢ, i=1..N)
wᵢ = V_sum > 0 ? W × Vᵢ / V_sum : W/N
xᵢ = Σ(wⱼ, j<i)
P_min = min(Lᵢ); P_max = max(Hᵢ)
yᵢ = P_max > P_min ? (P_max-Hᵢ)/(P_max-P_min) × H_svg : 300
hᵢ = P_max > P_min ? (Hᵢ-Lᵢ)/(P_max-P_min) × H_svg : 0
LastVolumeAverage = V_sum/N
```

## 默认参数

```text
VolumePeriod = 20
CandleType = 1 min
```

## 源代码

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
