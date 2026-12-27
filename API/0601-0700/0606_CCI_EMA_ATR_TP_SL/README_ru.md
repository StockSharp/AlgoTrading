# Стратегия CCI + EMA с процентным или ATR TP/SL

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Эта стратегия использует индекс товарного канала (CCI) с опциональным фильтром EMA и подтверждением RSI.
Сделки открываются, когда CCI выходит из экстремальных зон и дополнительные фильтры допускают торговлю.
Тейк-профит и стоп-лосс рассчитываются либо как проценты от цены входа, либо на основе ATR с заданным соотношением риск/прибыль.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
TP = (high + low + close) / 3
CCI = (TP - SMA(TP, CciLength)) / (0.015 * mean_absolute_deviation(TP, CciLength))
EMA = EMA(close, EmaLength); Wilder_RSI = Wilder_RSI(close, RsiLength)
signal_Wilder_ATR = Wilder_ATR(AtrLength)
long = cross_up(CCI, Oversold) && (!IsEmaFilterEnabled || close > EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI < RsiOversold)
short = cross_down(CCI, Overbought) && (!IsEmaFilterEnabled || close < EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI > RsiOverbought)
flat && (long || short) -> target = side * Volume
distance = signal_Wilder_ATR * AtrMultiplier if IsAtrRisk else actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
held -> exit_on_subsequent_high_low_stop_or_profit
held_long && cross_up(CCI, Overbought) -> target = 0
held_short && cross_down(CCI, Oversold) -> target = 0
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Защитные уровни отсчитываются от фактических входных исполнений. High/low проверяются на следующих завершённых свечах; после свечи отправляется рыночная заявка на полное закрытие. При касании обоих уровней приоритет у стопа.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CciLength` | `20` |
| `Oversold` | `-100` |
| `Overbought` | `100` |
| `IsEmaFilterEnabled` | `true` |
| `EmaLength` | `200` |
| `IsRsiFilterEnabled` | `false` |
| `RsiLength` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `IsAtrRisk` | `true` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `CandleType` | `00:01:00` |
