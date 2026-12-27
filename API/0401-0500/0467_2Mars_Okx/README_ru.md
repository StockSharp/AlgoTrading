# Стратегия 2Mars OKX

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Эта стратегия сочетает пересечение скользящих средних с фильтром SuperTrend. Полосы Боллинджера задают цели по прибыли, а стоп-лосс на основе ATR ограничивает риск.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
L := cross_up(EMA(SignalLength),EMA(BasisLength)) && C>SuperTrend
S := cross_down(EMA(SignalLength),EMA(BasisLength)) && C<SuperTrend
X_L := H>=BB.upper || C<=E-entry_ATR*StopAtrMultiplier
X_S := L<=BB.lower || C>=E+entry_ATR*StopAtrMultiplier
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 30 min |
| BasisLength | 30 |
| SignalLength | 20 |
| SupertrendPeriod | 20 |
| SupertrendMultiplier | 4 |
| BbLength | 30 |
| BbWidth | 3 |
| CooldownBars | 10 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |

## Исходный код

- [C#](CS/TwoMarsOkxStrategy.cs)
- [Python](PY/two_mars_okx_strategy.py)
