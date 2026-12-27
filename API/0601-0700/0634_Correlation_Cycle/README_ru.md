# Стратегия Correlation Cycle

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия реализует идеи Джона Эллерса: Correlation Cycle, Correlation Angle и Market State. Она вычисляет корреляцию цены с синусоидальными компонентами и определяет угол корреляции. При устойчивом положительном угле открывается длинная позиция, при устойчивом отрицательном угле — короткая.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
x[k] = close[k_bars_ago], k = 0 .. Period-1
real = Pearson(x[k], cos(2*pi*k/Period))
imaginary = Pearson(x[k], -sin(2*pi*k/Period))
angle = atan2(-imaginary, real) * 180/pi
if angle < previous_angle && previous_angle - angle < 270: angle = previous_angle
stable = abs(angle - previous_angle) < MarketStateThreshold
target = +Volume if stable && angle > 0 else -Volume if stable && angle < 0 else 0
undefined_correlation -> no_signal
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `Period` | `20` |
| `MarketStateThreshold` | `9` |
| `CandleType` | `00:01:00` |
