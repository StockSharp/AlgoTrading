# Estrategia 2Mars OKX

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia combina un cruce de medias móviles con un filtro SuperTrend. Las Bollinger Bands proporcionan objetivos de beneficio mientras que un stop loss basado en ATR limita el riesgo.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := cross_up(EMA(SignalLength),EMA(BasisLength)) && C>SuperTrend
S := cross_down(EMA(SignalLength),EMA(BasisLength)) && C<SuperTrend
X_L := H>=BB.upper || C<=E-entry_ATR*StopAtrMultiplier
X_S := L<=BB.lower || C>=E+entry_ATR*StopAtrMultiplier
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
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

## Código fuente

- [C#](CS/TwoMarsOkxStrategy.cs)
- [Python](PY/two_mars_okx_strategy.py)
