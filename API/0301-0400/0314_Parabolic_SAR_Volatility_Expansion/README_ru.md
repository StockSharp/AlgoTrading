# Parabolic SAR Volatility Expansion

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
s = SAR(SarAf,SarMaxAf); a = ATR(AtrPeriod)
active = a >= SMA(a,AtrPeriod)+VolatilityExpansionFactor*SD(a,AtrPeriod)

L_entry: active AND C > s
S_entry: active AND C < s
X_L: C <= s OR NOT active
X_S: C >= s OR NOT active
```

Новый вход разрешён из нулевой позиции. При открытой позиции приоритет имеют сигналы выхода. Одна рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует следующую.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

`CooldownBars`

Локальная штатная защита использует фактическую цену исполнения, контролирует bid/ask и закрывает всю позицию по рынку. Указанные ниже расстояния SL и TP заданы в процентах; отсутствующий TP означает отсутствие тейк-профита.

```text
SL = StopLossPercent %
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `SarAf` | `0.02m` |
| `SarMaxAf` | `0.2m` |
| `AtrPeriod` | `14` |
| `VolatilityExpansionFactor` | `2m` |
| `CooldownBars` | `84` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Исходный код

[C#](CS/ParabolicSarWithVolatilityExpansionStrategy.cs) | [Python](PY/parabolic_sar_volatility_expansion_strategy.py)
