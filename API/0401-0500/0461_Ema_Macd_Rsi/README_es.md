# Estrategia EMA MACD RSI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia que combina el filtro de tendencia con EMA, cruces de MACD y niveles de RSI.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
MACD := EMA(C,12)-EMA(C,26); signal := EMA(MACD,9)
L := EMA(FastEmaLength)>EMA(SlowEmaLength) && cross_up(MACD,signal) && RsiBuyLevel<RSI(RsiLength)<70
S := EMA(FastEmaLength)<EMA(SlowEmaLength) && cross_down(MACD,signal) && 30<RSI(RsiLength)<RsiSellLevel
opposite_signal => reverse_full_position
opposite_signal && entry_cooldown => target=0
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 5 min |
| FastEmaLength | 50 |
| SlowEmaLength | 200 |
| RsiLength | 14 |
| RsiBuyLevel | 45 |
| RsiSellLevel | 55 |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/EmaMacdRsiStrategy.cs)
- [Python](PY/ema_macd_rsi_strategy.py)
