# Donchian Sentiment Spike

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Закрытие за границей предыдущего канала Дончиана даёт вход только при одновременном всплеске опубликованного индекса настроений в ту же сторону.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
s=published Sentiment; mu=SMA(s,SentimentPeriod); sigma=SD(s,SentimentPeriod)
mid=(U[t-1]+D[t-1])/2

L_entry: C > U[t-1] AND s > mu+SentimentMultiplier*sigma
S_entry: C < D[t-1] AND s < mu-SentimentMultiplier*sigma
X_L: C < mid OR s < 0
X_S: C > mid OR s > 0
```

Задайте SignalHistoryFile с указанным ниже заголовком CSV. PublishedAt — время UTC в формате .NET O с семью знаками дробной секунды и Z. Используется последняя публикация не позже OpenTime свечи и не старше SignalMaxAge. Sentiment должен быть в [-1,1], IV — положительным, OI и put/call ratio — неотрицательными. Некорректные строки и дубли пары инструмент/публикация запрещают запуск. Отсутствие или устаревание данных блокирует вход и закрывает открытую позицию; факторы не выдумываются из OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

Локальная защита отсчитывает уровни от фактической цены входа, следит за bid и ask и закрывает всю позицию по рынку. Цена исполнения может отличаться от уровня срабатывания.

```text
SL = StopLoss %
TP = 2%
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `DonchianPeriod` | `20` |
| `SentimentPeriod` | `20` |
| `SentimentMultiplier` | `2m` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Исходный код

[C#](CS/DonchianWithSentimentSpikeStrategy.cs) | [Python](PY/donchian_with_sentiment_spike_strategy.py)
