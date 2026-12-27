# Ichimoku Volume Cluster

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
T,K,A,B = Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
spike = V > SMA(V,VolumeAvgPeriod) + VolumeStdDevMultiplier*SD(V,VolumeAvgPeriod)

L_entry: spike AND C > max(A,B) AND T > K
S_entry: spike AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A и B — смещённые значения Senkou штатного индикатора Ichimoku StockSharp. Цена между границами облака не разрешает вход.

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `VolumeAvgPeriod` | `20` |
| `VolumeStdDevMultiplier` | `2.0m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Исходный код

[C#](CS/IchimokuVolumeClusterStrategy.cs) | [Python](PY/ichimoku_volume_cluster_strategy.py)
