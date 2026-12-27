# SMC BB Breakout стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия объединяет пробой полос Боллинджера с элементами Smart Money Concepts. Позиция открывается при пробое полосы в сторону смены структуры рынка. Дополнительно можно требовать свечу импульса с большим телом. Закрытие происходит при возврате к средней полосе или выходе за уровни последнего order block.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
BB := SMA(C,BbLength) +/- population_std(C,BbLength)*BbWidth
pivot_confirmation := SwingLength left_bars + SwingLength right_bars
structure := cross(C, last_confirmed_swing)
momentum := !IsMomentumFilterEnabled || abs(C-O)/(H-L) >= MomentumBodyPercent
L := cross_up(C,BB.upper) && structure=up && momentum
S := cross_down(C,BB.lower) && structure=down && momentum
bull_block := low(last_bear_candle_before_structure_break)
bear_block := high(last_bull_candle_before_structure_break)
X_L := C < BB.middle || C < bull_block
X_S := C > BB.middle || C > bear_block
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 30 min |
| BbLength | 34 |
| BbWidth | 2 |
| MomentumBodyPercent | 0.5 |
| CooldownBars | 10 |
| SwingLength | 2 |
| IsMomentumFilterEnabled | true |

## Исходный код

- [C#](CS/SmcBbBreakoutStrategy.cs)
- [Python](PY/smc_bb_breakout_strategy.py)
