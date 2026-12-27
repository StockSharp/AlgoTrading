# Стратегия Arpit Bollinger Band

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия пробоя полос Боллинджера. Анализирует свечу, которая закрылась за пределами полос две свечи назад, и входит при пробое её экстремума текущей ценой.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
BB := EMA(C,BollingerLength) +/- population_std*BollingerMultiplier
L := position=0 && C[-2]<BB.lower[-2] && H>H[-2]
S := position=0 && C[-2]>BB.upper[-2] && L<L[-2]
buffer := entry_candle_range*StopBufferPercent/100
long_stop := entry_low-buffer; short_stop := entry_high+buffer
take := E +/- abs(E-stop)*RewardRatio
stop_or_take => target=0
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| BollingerLength | 20 |
| BollingerMultiplier | 1.5 |
| CooldownBars | 350 |
| StopBufferPercent | 5 |
| RewardRatio | 2 |

## Исходный код

- [C#](CS/ArpitBollingerBandStrategy.cs)
- [Python](PY/arpit_bollinger_band_strategy.py)
