# Equivolume Overlay Volume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Módulo de visualização de volume sem negociação. AcceptCandle aceita apenas novas velas concluídas e ignora ativas, repetidas e antigas. Rejeita volume negativo e máxima inferior à mínima. GetBoxes retorna x, y, largura, altura e sinal(close-open) das últimas VolumePeriod velas em 1000×600. Com intervalo de preço zero, y=300 e altura=0; janela vazia retorna nenhuma caixa e média zero. RenderSvg gera SVG independente com retângulos verdes/vermelhos/cinzas. A assinatura normal desenha velas de preço sem mostrar automaticamente larguras personalizadas. Reinício e clone começam vazios. O módulo não envia ordens.

## Regras de negociação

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

## Parâmetros padrão

```text
VolumePeriod = 20
CandleType = 1 min
```

## Código-fonte

[C#](CS/EquivolumeOverlayVolumeBarsStrategy.cs) | [Python](PY/equivolume_overlay_volume_bars_strategy.py)
