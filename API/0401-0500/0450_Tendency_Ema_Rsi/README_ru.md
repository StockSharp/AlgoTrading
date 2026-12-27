# Стратегия Tendency EMA + RSI

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
A/B/Cema = EMA(C, EmaALength/EmaBLength/EmaCLength); rsi = RSI(C, RsiLength)
L: IsLongEnabled AND A crosses above B AND A > Cema AND B > Cema AND C > O
S: IsShortEnabled AND A crosses below B AND A < Cema AND B < Cema AND C < O
X_L: rsi > 70; X_S: rsi < 30; exits take priority
ProfitBars > 0 AND held_bars >= ProfitBars AND (C - actual_average_entry) * position_sign > 0 => X
```

Обрабатываются новые завершённые свечи после полного прогрева индикаторов. SMA и стандартное отклонение генеральной совокупности включают текущее закрытие; EMA начинается с SMA, ATR/RSI используют сглаживание Уайлдера. Заявка доводит фактическую позицию до +Volume, -Volume или нуля. Повтор времени и незавершённая заявка исключают повторную отправку.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `30 min` |
| `RsiLength` | `14` |
| `EmaALength` | `10` |
| `EmaBLength` | `20` |
| `EmaCLength` | `100` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |
| `ProfitBars` | `0` |

## Данные и исполнение

[C#](CS/TendencyEmaRsiStrategy.cs) · [Python](PY/tendency_ema_rsi_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
