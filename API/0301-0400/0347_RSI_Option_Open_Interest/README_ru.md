# RSI Option Open Interest

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Для лонга нужен новый всплеск открытого интереса по коллам одновременно с падением RSI ниже 35. Для шорта — всплеск по путам и рост RSI выше 65.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
r=RSI(RsiPeriod); c,p=published CallOpenInterest,PutOpenInterest
call=c>SMA(c,OiPeriod)+OiDeviationFactor*SD(c,OiPeriod)
put=p>SMA(p,OiPeriod)+OiDeviationFactor*SD(p,OiPeriod)

L_entry: r[t-1] >= 35 AND r < 35 AND call AND NOT call[t-1]
S_entry: r[t-1] <= 65 AND r > 65 AND put AND NOT put[t-1]
X_L: r >= 52
X_S: r <= 48
```

Задайте SignalHistoryFile с указанным ниже заголовком CSV. PublishedAt — время UTC в формате .NET O с семью знаками дробной секунды и Z. Используется последняя публикация не позже OpenTime свечи и не старше SignalMaxAge. Sentiment должен быть в [-1,1], IV — положительным, OI и put/call ratio — неотрицательными. Некорректные строки и дубли пары инструмент/публикация запрещают запуск. Отсутствие или устаревание данных блокирует вход и закрывает открытую позицию; факторы не выдумываются из OHLC.

```csv
PublishedAt,SecurityId,CallOpenInterest,PutOpenInterest
```

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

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
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `OiPeriod` | `20` |
| `OiDeviationFactor` | `2m` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Исходный код

[C#](CS/RsiWithOptionOpenInterestStrategy.cs) | [Python](PY/rsi_with_option_open_interest_strategy.py)
