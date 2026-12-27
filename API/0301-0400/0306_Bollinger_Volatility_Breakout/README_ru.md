# Bollinger Volatility Breakout

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
B = Bollinger(C, BollingerPeriod, BollingerDeviation)
a = ATR(AtrPeriod); mu = SMA(a, AtrPeriod); sigma = SD(a, AtrPeriod)
active = a >= mu + AtrDeviationMultiplier*sigma; E0 = C at entry signal
stop = E0 - side*StopLossMultiplier*a[entry signal]

L_entry: active AND a > 0 AND C >= B.upper
S_entry: active AND a > 0 AND C <= B.lower
X_L: C <= B.middle OR NOT active OR C <= stop
X_S: C >= B.middle OR NOT active OR C >= stop
```

Новый вход разрешён из нулевой позиции. При открытой позиции приоритет имеют сигналы выхода. Одна рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует следующую.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

`CooldownBars`

Расстояние стопа фиксируется по ATR сигнала входа и отсчитывается от закрытия этого сигнала E0 с множителем StopLossMultiplier. Проверка идёт по завершённым закрытиям, выход — по рынку; тейк-профита нет.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerDeviation` | `2m` |
| `AtrPeriod` | `14` |
| `AtrDeviationMultiplier` | `2m` |
| `StopLossMultiplier` | `2m` |
| `CooldownBars` | `84` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Исходный код

[C#](CS/BollingerVolatilityBreakoutStrategy.cs) | [Python](PY/bollinger_volatility_breakout_strategy.py)
