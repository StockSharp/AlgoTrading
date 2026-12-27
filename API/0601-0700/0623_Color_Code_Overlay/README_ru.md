# Стратегия Color Code Overlay

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Торгует по изменению цвета свечей, вычисленному по собственной формуле, с фиксированными стоп-лоссом и тейк-профитом в пунктах.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
qualified = high > low && abs(close - open) > (high - low) * 0.01
color = sign(close - open) if qualified else previous_color
UTC_session = [StartTime, EndTime), wrapping_midnight_if_StartTime > EndTime
stop = actual_average_entry - side * StopLossPips * PriceStep
profit = actual_average_entry + side * TakeProfitPips * PriceStep
held && subsequent_high_low_stop_or_profit_reached -> close_and_return_even_outside_entry_session
inside_session && red_to_green -> target = +Volume if allowed(Buy) else 0
inside_session && green_to_red -> target = -Volume if allowed(Sell) else 0
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Защитные уровни отсчитываются от фактических входных исполнений. High/low проверяются на следующих завершённых свечах; после свечи отправляется рыночная заявка на полное закрытие. При касании обоих уровней приоритет у стопа.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `TradeDirection` | `null` |
| `StartTime` | `00:00:00` |
| `EndTime` | `1.00:00:00` |
| `StopLossPips` | `100` |
| `TakeProfitPips` | `200` |
| `CandleType` | `00:01:00` |
