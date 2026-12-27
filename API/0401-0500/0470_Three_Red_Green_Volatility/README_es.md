# Estrategia Tres Rojas / Tres Verdes con Filtro ATR

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Entra en largo después de tres velas bajistas consecutivas si el ATR está por encima de su SMA de 30 períodos. Sale después de tres velas alcistas o cuando se alcanza la duración máxima de la operación.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := consecutive_red_candles>=3 && (AtrPeriod=0 || ATR(AtrPeriod)>SMA(ATR,30))
S := false
X_L := observed_holding_bars>=MaxTradeDuration || (IsGreenExitEnabled && consecutive_green_candles>=3)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| MaxTradeDuration | 20 |
| AtrPeriod | 14 |
| CooldownBars | 12 |
| IsGreenExitEnabled | true |

## Código fuente

- [C#](CS/ThreeRedGreenVolatilityStrategy.cs)
- [Python](PY/three_red_green_volatility_strategy.py)
