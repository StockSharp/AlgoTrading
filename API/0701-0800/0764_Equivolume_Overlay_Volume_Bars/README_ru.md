# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Неторговый модуль визуализации объёма. AcceptCandle принимает только новые завершённые свечи; активные, повторные и устаревшие игнорируются. Отрицательный объём и максимум ниже минимума отвергаются. GetBoxes возвращает x, y, ширину, высоту и знак close-open для последних VolumePeriod свечей на поле 1000×600. При нулевом диапазоне цен y=300 и высота=0; пустое окно даёт пустой список и нулевой средний объём. RenderSvg создаёт отдельный SVG с зелёными, красными и серыми прямоугольниками. Обычная подписка рисует ценовые свечи, но не отображает нестандартную ширину автоматически. Сброс и клон начинают с пустого окна. Заявок модуль не отправляет.

## Торговые правила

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

## Параметры по умолчанию

```text
VolumePeriod = 20
CandleType = 1 min
```

## Исходный код

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
