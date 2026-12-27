# Stochastic Implied Volatility Skew

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия сравнивает разницу подразумеваемой волатильности путов и коллов с её средним. При повышенной разнице и низком K стохастика она покупает, при обратном сочетании открывает шорт.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
Kraw=100*(C-lowest(L,StochLength))/(highest(H,StochLength)-lowest(L,StochLength))
K=SMA(Kraw,StochK); D=SMA(K,StochD)
skew=published PutIv-published CallIv; mean=SMA(skew,IvPeriod)

L_entry: K < 25 AND skew > mean
S_entry: K > 75 AND skew < mean
X_L: K >= 50
X_S: K <= 50
```

До торговли должны сформироваться оба окна сглаживания K и D.

Задайте SignalHistoryFile с указанным ниже заголовком CSV. PublishedAt — время UTC в формате .NET O с семью знаками дробной секунды и Z. Используется последняя публикация не позже OpenTime свечи и не старше SignalMaxAge. Sentiment должен быть в [-1,1], IV — положительным, OI и put/call ratio — неотрицательными. Некорректные строки и дубли пары инструмент/публикация запрещают запуск. Отсутствие или устаревание данных блокирует вход и закрывает открытую позицию; факторы не выдумываются из OHLC.

```csv
PublishedAt,SecurityId,CallIv,PutIv
```

Новый вход разрешён из нулевой позиции. При открытой позиции приоритет имеют сигналы выхода. Одна рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует следующую.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

`CooldownBars`

Локальная защита отсчитывает уровни от фактической цены входа, следит за bid и ask и закрывает всю позицию по рынку. Цена исполнения может отличаться от уровня срабатывания.

```text
SL = StopLoss %
TP = 2%
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `StochLength` | `14` |
| `StochK` | `3` |
| `StochD` | `3` |
| `IvPeriod` | `20` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Исходный код

[C#](CS/StochasticImpliedVolatilitySkewStrategy.cs) | [Python](PY/stochastic_implied_volatility_skew_strategy.py)
