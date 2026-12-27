# Ночная аномалия настроений

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — Обязательный путь |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## Данные и исполнение

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile обязателен и использует указанный заголовок CSV. Sentiment находится в [-1,1], PublishedAt задаётся в UTC .NET O, повтор пары публикация/инструмент запрещён. На закрытии сессии берётся последнее значение, уже опубликованное к фактическому закрытию свечи и не старше MaxAge. При превышении EntryThreshold вход выполняется один раз за дату; вся фактическая позиция закрывается на первой завершённой свече после SessionOpen следующего буднего дня. Пятничная позиция может оставаться на выходные. Отдельных стопов и тейк-профитов нет.

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
