# Стратегия BB Breakout Momentum Squeeze

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия BB Breakout Momentum Squeeze объединяет осциллятор пробоя полос Боллинджера с фильтром «сжатия» волатильности. «Сжатие» определяется, когда полосы Боллинджера выходят за пределы каналов Кельтнера, что указывает на потенциальное расширение. При таком расширении и пересечении бычьего осциллятора выше порога открывается длинная позиция, а пересечение медвежьего осциллятора запускает короткую. Выход основан на полосе ATR и цели по соотношению риск‑прибыль.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
bull := 100*SMA(max(C-BB.upper,0))/SMA(abs(C-BB.upper))
bear := 100*SMA(max(BB.lower-C,0))/SMA(abs(BB.lower-C))
squeeze_off := squeeze_BB.upper>KC.upper || squeeze_BB.lower<KC.lower
KC := EMA(C,SqueezeLength) +/- ATR(SqueezeLength)*KcMultiplier
L/S := position=0 && squeeze_off && cross_up(bull/bear,Threshold)
long_stop := SMA(C-ATR*AtrMultiplier,3)[entry]
short_stop := SMA(C+ATR*AtrMultiplier,3)[entry]
take := E +/- abs(E-stop)*RrRatio
stop_or_take => target=0
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 5 min |
| BbLength | 14 |
| BbMultiplier | 1.0 |
| Threshold | 50 |
| SqueezeLength | 20 |
| SqueezeBbMultiplier | 2.0 |
| KcMultiplier | 2.0 |
| AtrLength | 30 |
| AtrMultiplier | 1.4 |
| RrRatio | 1.5 |

## Исходный код

- [C#](CS/BbBreakoutMomentumSqueezeStrategy.cs)
- [Python](PY/bb_breakout_momentum_squeeze_strategy.py)
