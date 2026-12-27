# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

注文を行わない出来高可視化モジュールです。AcceptCandle は新しい確定足だけを受け付け、未確定・重複・古い足を無視します。負の出来高や高値が安値未満の足は拒否します。GetBoxes は直近 VolumePeriod 本の x、y、幅、高さ、sign(close-open) を 1000×600 座標で返します。値幅ゼロなら y=300、高さ=0、空の窓なら矩形なし・平均ゼロです。RenderSvg は緑・赤・灰色の矩形を独立した SVG にします。通常のチャート購読は価格足を描き、独自幅を自動表示しません。リセットと複製は空の窓から開始し、注文は送信しません。

## 売買ルール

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

## 既定のパラメーター

```text
VolumePeriod = 20
CandleType = 1 min
```

## ソースコード

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
