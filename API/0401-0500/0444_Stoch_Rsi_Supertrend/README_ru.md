# Стратегия Stochastic RSI SuperTrend

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
rsi = RSI(C, RsiLength); raw = 100 * (rsi - min(rsi, StochLength)) / (max(rsi, StochLength) - min(rsi, StochLength)); flat_range => raw = 50
K = SMA(raw, KLength); D = SMA(K, DLength); ema = EMA(C, EmaLength); ST = SuperTrend(SupertrendLength, SupertrendMultiplier)
L: IsLongEnabled AND C > ema AND ST.up AND K < 20 AND K crosses above D
S: IsShortEnabled AND C < ema AND NOT ST.up AND K > 80 AND K crosses below D
X_L: K > 80 AND K crosses below D; X_S: K < 20 AND K crosses above D; exits take priority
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
| `EmaLength` | `50` |
| `SupertrendLength` | `11` |
| `SupertrendMultiplier` | `2.0` |
| `CooldownBars` | `10` |
| `StochLength` | `14` |
| `KLength` | `3` |
| `DLength` | `3` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |

## Данные и исполнение

[C#](CS/StochRsiSupertrendStrategy.cs) · [Python](PY/stoch_rsi_supertrend_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
