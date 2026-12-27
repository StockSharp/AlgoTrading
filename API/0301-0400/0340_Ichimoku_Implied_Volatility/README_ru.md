# Ichimoku Implied Volatility

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
v=published ImpliedVolatility; active=v > SMA(v,IVPeriod)
bull=C>max(A,B) AND T>K AND active; bear=C<min(A,B) AND T<K AND active

L_entry: bull AND NOT bull[t-1]
S_entry: bear AND NOT bear[t-1]
X_L: C <= max(A,B) OR C < K
X_S: C >= min(A,B) OR C > K
```

A и B — смещённые значения Senkou штатного индикатора Ichimoku StockSharp. Цена между границами облака не разрешает вход.

Задайте SignalHistoryFile с указанным ниже заголовком CSV. PublishedAt — время UTC в формате .NET O с семью знаками дробной секунды и Z. Используется последняя публикация не позже OpenTime свечи и не старше SignalMaxAge. Sentiment должен быть в [-1,1], IV — положительным, OI и put/call ratio — неотрицательными. Некорректные строки и дубли пары инструмент/публикация запрещают запуск. Отсутствие или устаревание данных блокирует вход и закрывает открытую позицию; факторы не выдумываются из OHLC.

```csv
PublishedAt,SecurityId,ImpliedVolatility
```

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

`CooldownBars`

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `IVPeriod` | `20` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Исходный код

[C#](CS/IchimokuWithImpliedVolatilityStrategy.cs) | [Python](PY/ichimoku_implied_volatility_strategy.py)
