# Estrategia Baseline2

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia entra en largo cuando el precio toca un soporte reciente mientras la EMA rápida está por encima de la EMA lenta y el RSI > 50. La entrada en corto se produce al tocar la resistencia con la EMA rápida por debajo de la EMA lenta y el RSI < 45. El volumen debe estar por encima de su promedio y el ADX por encima de 15. Las salidas utilizan stop-loss y take profit basados en ATR.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
support/resistance := min(L)/max(H) of prior SupportLength candles
filter := V>SMA(V,VolumeLength) && ADX(AdxLength)>15
L := filter && L<=support && fast_EMA>slow_EMA && RSI>50
S := filter && H>=resistance && fast_EMA<slow_EMA && RSI<45
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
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

## Código fuente

- [C#](CS/Baseline2Strategy.cs)
- [Python](PY/baseline2_strategy.py)
