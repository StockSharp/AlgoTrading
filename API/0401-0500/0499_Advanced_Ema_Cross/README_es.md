# Estrategia Avanzada de Cruce de EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia va largo cuando una EMA de corto plazo cruza por encima de una EMA de largo plazo, filtrando señales con ATR normalizado, fuerza de tendencia ADX y una verificación de dirección de SuperTrend. Los niveles de stop-loss y take-profit se adaptan en función de la fortaleza del USD inferida a partir de una EMA de 50 períodos.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
bull_regime := C>=EMA(RegimeEmaLength)
nATR := 100*ATR(AtrLength)/C
threshold := bull_regime ? BullAtrThreshold : BearAtrThreshold
L := cross_up(EMA(EmaShortLength),EMA(EmaLongLength)) && C>SuperTrend && nATR>threshold
S := false
stop := E*(1-entry_regime_stop_percent/100)
take := E*(1+entry_regime_take_percent/100)
X_L := C<=stop || C>=take || (holding_bars>=MinimumHoldBars && (opposite_EMA_cross || ADX>AdxHighLevel))
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| EmaShortLength | 8 |
| EmaLongLength | 20 |
| AdxPeriod | 14 |
| AdxHighLevel | 20 |
| CooldownBars | 10 |
| AtrLength | 14 |
| SupertrendLength | 10 |
| SupertrendMultiplier | 3 |
| RegimeEmaLength | 50 |
| BullAtrThreshold | 0.1 |
| BearAtrThreshold | 0.2 |
| MinimumHoldBars | 3 |
| BullStopPercent | 1 |
| BullTakePercent | 2 |
| BearStopPercent | 2 |
| BearTakePercent | 3 |

## Código fuente

- [C#](CS/AdvancedEmaCrossStrategy.cs)
- [Python](PY/advanced_ema_cross_strategy.py)
