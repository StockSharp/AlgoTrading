# Стратегия Squeeze Pro Overlays

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
BB = SMA(C, SqueezeLength) +/- BbMultiplier * SD_population(C, SqueezeLength)
KC(width) = EMA(C, SqueezeLength) +/- width * ATR(SqueezeLength)
widths = KeltnerNarrow < KeltnerMedium < KeltnerWide; LastSqueezeLevel = Narrow / Medium / Wide / None
release: previous_level != None AND current_level == None
L: release AND linear_regression_slope(C, SqueezeLength) > 0; S: release AND slope < 0
opposite_release => reverse_or_flat_during_entry_cooldown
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
| `SqueezeLength` | `20` |
| `CooldownBars` | `10` |
| `BbMultiplier` | `2` |
| `KeltnerNarrow` | `1` |
| `KeltnerMedium` | `1.5` |
| `KeltnerWide` | `2` |

## Данные и исполнение

[C#](CS/SqueezeProOverlaysStrategy.cs) · [Python](PY/squeeze_pro_overlays_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
