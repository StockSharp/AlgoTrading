# RSI CCI Williams %R

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Los tres osciladores deben superar sus umbrales simultáneamente en una vela terminada. Solo entra desde cero. El objetivo y stop nativos locales protegen ejecuciones reales mediante bid/ask y salida a mercado; por defecto son 2% de beneficio y 1% de pérdida en velas de 45 minutos. Las condiciones opuestas no invierten por sí solas una posición abierta.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
R = RSI(C,RsiPeriod)
K = CCI(CciPeriod)
W = WilliamsR(WilliamsRPeriod)

L: R < RsiOversold ∧ K < CciOversold ∧ W < WilliamsOversold
S: R > RsiOverbought ∧ K > CciOverbought ∧ W > WilliamsOverbought
X_L: bid ≤ E×(1-StopLossPercent/100) ∨ bid ≥ E×(1+TakeProfitPercent/100)
X_S: ask ≥ E×(1+StopLossPercent/100) ∨ ask ≤ E×(1-TakeProfitPercent/100)
```

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

## Parámetros predeterminados

```text
RsiPeriod = 14
CciPeriod = 20
WilliamsRPeriod = 14
RsiOversold = 30
RsiOverbought = 70
CciOversold = -100
CciOverbought = 100
WilliamsOversold = -80
WilliamsOverbought = -20
TakeProfitPercent = 2
StopLossPercent = 1
CandleType = 45 min
```

## Código fuente

[C#](CS/RsiCciWilliamsRStrategy.cs) | [Python](PY/rsi_cci_williams_r_strategy.py)
