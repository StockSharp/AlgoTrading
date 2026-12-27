# Стратегия Cnagda Fixed Swing

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия использует свечи Heikin Ashi и работает в двух режимах:
- **RSI**: вход при пересечении короткой и длинной EMA RSI на повышенном объёме.
- **Scalp**: вход по пересечению EMA и WMA от закрытия Heikin Ashi.

Стоп-лосс ставится на последнем свинге, тейк-профит рассчитывается по фиксированному соотношению риск/прибыль.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HA_close = (open + high + low + close) / 4
input = Wilder_RSI(HA_close, RsiLength) if IsRsiMode else HA_close
fast = EMA(input, FastLength)
slow = EMA(input, SlowLength) if IsRsiMode else WMA(input, SlowLength)
side = +1 if cross_up(fast, slow) else -1 if cross_down(fast, slow) else 0
flat && side != 0 && (!IsRsiMode || volume > SMA(volume, VolumeLength)) -> target = side * Volume
stop = lowest_raw_low(SwingLookback) for long; highest_raw_high(SwingLookback) for short
profit = actual_average_entry + side * RiskReward * max(0, side * (actual_average_entry - stop))
held -> exit_on_subsequent_high_low_stop_or_profit
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Защитные уровни отсчитываются от фактических входных исполнений. High/low проверяются на следующих завершённых свечах; после свечи отправляется рыночная заявка на полное закрытие. При касании обоих уровней приоритет у стопа.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `IsRsiMode` | `true` |
| `SwingLookback` | `10` |
| `RiskReward` | `2` |
| `RsiLength` | `14` |
| `FastLength` | `5` |
| `SlowLength` | `20` |
| `VolumeLength` | `20` |
| `CandleType` | `00:01:00` |
