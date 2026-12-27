# Robot de Trading BTC

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia de ruptura que usa el canal Donchian. Abre una operación larga cuando el precio supera la banda superior y una operación corta cuando el precio cae por debajo de la banda inferior. Un trailing stop y un take-profit se calculan como porcentajes del precio actual.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
channel := prior BarsN candles, excluding current
session := UTC StartHour-EndHour, including overnight ranges
L := session && C>channel.high
S := session && C<channel.low
stop := E +/- StopLossPercent%
take := E +/- TakeProfitPercent%
trail := favorable_peak +/- TrailingPercent%
protection_scope := all_hours
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| StopLossPercent | 3 |
| TakeProfitPercent | 5 |
| CandleType | 1 min |
| BarsN | 20 |
| TrailingPercent | 2 |
| StartHour | 0 |
| EndHour | 24 |

## Código fuente

- [C#](CS/BtcTradingRobotStrategy.cs)
- [Python](PY/btc_trading_robot_strategy.py)
