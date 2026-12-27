# Стратегия Baseline2

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия открывает лонг при касании поддержки, когда быстрая EMA выше медленной и RSI > 50. Шорт открывается при касании сопротивления, если быстрая EMA ниже медленной и RSI < 45. Объем должен превышать среднее значение, а ADX быть выше 15. Выход осуществляется по стопу и тейку, основанным на ATR.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
support/resistance := min(L)/max(H) of prior SupportLength candles
filter := V>SMA(V,VolumeLength) && ADX(AdxLength)>15
L := filter && L<=support && fast_EMA>slow_EMA && RSI>50
S := filter && H>=resistance && fast_EMA<slow_EMA && RSI<45
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| FastEmaLength | 9 |
| SlowEmaLength | 21 |
| RsiLength | 14 |
| CooldownBars | 350 |
| CandleType | 1 min |
| SupportLength | 20 |
| VolumeLength | 20 |
| AdxLength | 14 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |
| TakeAtrMultiplier | 3 |

## Исходный код

- [C#](CS/Baseline2Strategy.cs)
- [Python](PY/baseline2_strategy.py)
