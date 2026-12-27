# Estrategia BB + RSI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia compra cuando el precio cierra por debajo de la banda inferior de Bollinger Bands mientras el RSI está por debajo del nivel de compra. La posición se cierra cuando el RSI sube por encima del nivel de salida o cuando el precio cae desde el máximo el porcentaje de paso trailing especificado.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := C<BB.lower && RSI<RsiBuyLevel
S := false
X_L := RSI>RsiExitLevel || C<=peak_close*(1-TrailingStep/100)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 5 min |
| BbPeriod | 20 |
| BbDeviation | 1.5 |
| RsiPeriod | 13 |
| RsiBuyLevel | 48 |
| RsiExitLevel | 52 |
| TrailingStep | 2 |

## Código fuente

- [C#](CS/BbRsiStrategy.cs)
- [Python](PY/bb_rsi_strategy.py)
