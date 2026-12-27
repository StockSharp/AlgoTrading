# Стратегия DCA с двойным трейлингом

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия открывает длинную позицию при пересечении быстрой EMA выше медленной. До двух страховочных ордеров выставляются при падении цены по ATR или процентным порогам. Выход осуществляется при смене тренда вниз или срабатывании стандартного либо «lock-in» трейлинг-стопа.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
fast = EMA(close, FastEmaPeriod); slow = EMA(close, SlowEmaPeriod)
flat && cross_up(fast, slow) && (!IsDateFilterEnabled || UTC_time >= StartTime) -> base_order
quantity = floor(USD_budget / signal_close / VolumeStep) * VolumeStep
quantity = min(quantity, floor(MaxVolume / VolumeStep) * VolumeStep) if MaxVolume is configured
quantity < (MinVolume if configured else VolumeStep) -> no_order
anchor = actual_average_base_entry
entry_Wilder_ATR = signal_Wilder_ATR(AtrLength)
initial_stop = actual_average_base_entry * (1 - TrailingStopPercent / 100)
safety_distance[k] = entry_Wilder_ATR * AtrSo[k]Multiplier
    if IsAtrSpacing else anchor * So[k]Percent / 100
held && (close <= previous_stop || cross_down(fast, slow)) -> close_and_return
best = max(best, close)
lock = lock || close >= actual_average_position_entry * (1 + LockInTriggerPercent / 100)
next_stop = max(previous_stop, best * (1 - TrailingStopPercent / 100),
    best * (1 - LockInTrailPercent / 100) if lock)
held && stage < 2 && bars_since_last_fill >= CooldownBars && close <= anchor - safety_distance[next] -> add_once
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Бюджеты USD предполагают инструмент с котировкой в USD/USDT. Объём считается по сигнальному close и округляется вниз по шагу в пределах ограничений инструмента; фактическая сумма зависит от рыночного исполнения. Завершённый close сначала проверяет прежний трейлинг-стоп, затем подтягивает его.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `FastEmaPeriod` | `12` |
| `SlowEmaPeriod` | `26` |
| `IsDateFilterEnabled` | `false` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `IsAtrSpacing` | `true` |
| `AtrLength` | `14` |
| `AtrSo1Multiplier` | `1` |
| `AtrSo2Multiplier` | `2` |
| `So1Percent` | `1` |
| `So2Percent` | `2` |
| `CooldownBars` | `1` |
| `BaseOrderUsd` | `1000` |
| `SafetyOrder1Usd` | `1000` |
| `SafetyOrder2Usd` | `2000` |
| `TrailingStopPercent` | `2` |
| `LockInTriggerPercent` | `1` |
| `LockInTrailPercent` | `0.5` |
| `CandleType` | `00:01:00` |
