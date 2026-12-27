# MACD Volume Cluster

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
h=MACD(FastMacdPeriod,SlowMacdPeriod)-EMA(MACD,MacdSignalPeriod)
spike=V > SMA(V,VolumePeriod)+VolumeDeviationFactor*SD(V,VolumePeriod)

L_entry: h > 0 AND spike
S_entry: h < 0 AND spike
X_L: h < 0
X_S: h > 0
```

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

Локальная штатная защита использует фактическую цену исполнения, контролирует bid/ask и закрывает всю позицию по рынку. Указанные ниже расстояния SL и TP заданы в процентах; отсутствующий TP означает отсутствие тейк-профита.

```text
SL = 1 %
TP = 2 %
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `FastMacdPeriod` | `12` |
| `SlowMacdPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `VolumePeriod` | `20` |
| `VolumeDeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Исходный код

[C#](CS/MacdVolumeClusterStrategy.cs) | [Python](PY/macd_volume_cluster_strategy.py)
