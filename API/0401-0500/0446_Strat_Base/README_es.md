# Estrategia de cruce EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
ema = EMA(C, EmaLength); L: IsLongEnabled AND C crosses above ema; S: IsShortEnabled AND C crosses below ema
X_L: C crosses below ema; X_S: C crosses above ema; enabled opposite entries reach the full opposite target
native take profit = TakeProfitPercent%; native stop loss = StopLossPercent%; zero disables each component
```

Se evalúan velas nuevas terminadas con indicadores formados. SMA y desviación poblacional incluyen el cierre actual; EMA inicia con SMA y ATR/RSI usan Wilder. Las órdenes ajustan la posición real a +Volume, -Volume o cero. Tiempos duplicados y órdenes pendientes impiden envíos duplicados.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

La protección porcentual nativa usa el precio medio real, vigila bid/ask y liquida toda la posición ejecutada a mercado. El precio de ejecución puede diferir del disparador.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `CandleType` | `30 min` |
| `EmaLength` | `20` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |

## Datos y ejecución

[C#](CS/StratBaseStrategy.cs) · [Python](PY/strat_base_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
