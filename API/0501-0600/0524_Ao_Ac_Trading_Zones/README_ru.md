# Стратегия зон торговли AO/AC

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия воспроизводит концепцию «AO/AC Trading Zones». Она сочетает осцилляторы AO и AC с фракталами Билла Вильямса, постепенно наращивая длинную позицию при ускорении импульса выше линии зубов аллигатора.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
AO := SMA((H+L)/2,AoFastLength)-SMA((H+L)/2,AoSlowLength)
AC := AO-SMA(AO,AcLength)
green := C>shifted_SMMA_teeth && C>EMA(EmaLength) && AO>AO[-1] && AC>AC[-1]
consecutive_green>=2 && layers<MaxPyramids => target=position+Volume
MaxPyramids<=5
confirmed_lower_fractal_high && confirmed_lower_fractal_low => target=0
fifth_consecutive_green => stop=max(previous_stop,current_low)
C<stop => target=0
fractal_confirmation := FractalLength left_bars + FractalLength right_bars
cooldown_scope := new_cycles
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| EmaLength | 50 |
| CooldownBars | 350 |
| CandleType | 1 min |
| TeethLength | 8 |
| TeethShift | 5 |
| AoFastLength | 5 |
| AoSlowLength | 34 |
| AcLength | 5 |
| FractalLength | 2 |
| MaxPyramids | 5 |

## Исходный код

- [C#](CS/AoAcTradingZonesStrategy.cs)
- [Python](PY/ao_ac_trading_zones_strategy.py)
