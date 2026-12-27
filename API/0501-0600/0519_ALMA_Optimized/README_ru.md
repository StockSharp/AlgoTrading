# Стратегия ALMA Optimized

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия сочетает среднюю ALMA, долгосрочную EMA, ADX, RSI и полосы Боллинджера. Фильтр по ATR обеспечивает достаточную волатильность. Для выхода используются ATR‑множители стоп‑лосса и тейк‑профита, а также необязательный выход по времени.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
volatility := ATR(AtrLength)/C>MinimumAtr
ALMA := Gaussian_weighted_average(oldest_to_newest,AlmaLength,offset=0.65,sigma=6)
L := volatility && C>EMA(EmaLength) && C>ALMA && RSI>30 && ADX>AdxLevel && C<BB.upper
S := volatility && cross_down(C,EMA(FastEmaLength))
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
ExitBars>0 && holding_bars>=ExitBars => target=0
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

Весам ALMA соответствуют цены от старой к новой. MinimumAtr — отношение ATR к цене: 0.005 означает 0.5%.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| AlmaLength | 9 |
| EmaLength | 72 |
| CooldownBars | 7 |
| CandleType | 5 min |
| FastEmaLength | 20 |
| AtrLength | 14 |
| AdxLength | 10 |
| RsiLength | 14 |
| BbLength | 20 |
| BbMultiplier | 3 |
| MinimumAtr | 0.005 |
| AdxLevel | 30 |
| StopAtrMultiplier | 5 |
| TakeAtrMultiplier | 4 |
| ExitBars | 0 |

## Исходный код

- [C#](CS/AlmaOptimizedStrategy.cs)
- [Python](PY/alma_optimized_strategy.py)
