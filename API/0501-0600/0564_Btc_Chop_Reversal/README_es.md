# Estrategia de Reversión BTC Chop

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia opera reversiones a corto plazo en BTC cuando el precio prueba las bandas ATR y el momentum cambia, combinando EMA, ATR, RSI, histograma MACD y un filtro de pico de volumen.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
histogram := MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
sell_pressure := H=L ? 0 : V*(H-C)/(H-L)
L := L<EMA-ATR*AtrMultiplier && RSI<RsiOversold && histogram>histogram[-1] && C>O && sell_pressure<=SMA(V,VolumeLength)*SellSpikeMultiplier
S := H>EMA+ATR*AtrMultiplier && RSI>RsiOverbought && histogram<histogram[-1] && C<O
native_local_take := TakeProfitPercent% of actual_entry
native_local_stop := StopLossPercent% of actual_entry
protection_order := market(full_actual_position)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

La presión vendedora se estima con V*(H-C)/(H-L) de la vela; no procede de un flujo externo.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| EmaPeriod | 23 |
| AtrLength | 55 |
| AtrMultiplier | 4.4 |
| RsiLength | 9 |
| RsiOverbought | 68 |
| RsiOversold | 28 |
| MacdFast | 14 |
| MacdSlow | 44 |
| MacdSignal | 3 |
| TakeProfitPercent | 0.75 |
| StopLossPercent | 0.4 |
| CandleType | 5 min |
| VolumeLength | 16 |
| SellSpikeMultiplier | 1.5 |

## Código fuente

- [C#](CS/BtcChopReversalStrategy.cs)
- [Python](PY/btc_chop_reversal_strategy.py)
