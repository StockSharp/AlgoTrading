# MACD Adaptive Histogram

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
h = MACD(FastPeriod, SlowPeriod) - EMA(MACD, SignalPeriod)
mu = SMA(h, HistogramAvgPeriod); sigma = SD(h, HistogramAvgPeriod)

L_entry: sigma > 0 AND h > 0 AND h >= mu + StdDevMultiplier*sigma
S_entry: sigma > 0 AND h < 0 AND h <= mu - StdDevMultiplier*sigma
X_L: h <= mu
X_S: h >= mu
```

Новый вход разрешён из нулевой позиции. При открытой позиции приоритет имеют сигналы выхода. Одна рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует следующую.

После сигнальной заявки пауза блокирует и входы, и сигнальные выходы на указанное число последующих сформированных отсчётов. Штатная защита продолжает работать.

`CooldownBars`

Локальная штатная защита использует фактическую цену исполнения, контролирует bid/ask и закрывает всю позицию по рынку. Указанные ниже расстояния SL и TP заданы в процентах; отсутствующий TP означает отсутствие тейк-профита.

```text
SL = StopLossPercent %
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `FastPeriod` | `12` |
| `SlowPeriod` | `26` |
| `SignalPeriod` | `9` |
| `HistogramAvgPeriod` | `20` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `16` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Исходный код

[C#](CS/MacdAdaptiveHistogramStrategy.cs) | [Python](PY/macd_adaptive_histogram_strategy.py)
