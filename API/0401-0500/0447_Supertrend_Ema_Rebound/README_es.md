# Estrategia SuperTrend + EMA Rebound

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
ema = EMA(C, EmaLength); ST = SuperTrend(AtrPeriod, AtrFactor)
L: IsLongEnabled AND (ST flips up OR (ST.up AND C[t-1] < ema[t-1] AND C > ema))
S: IsShortEnabled AND (ST flips down OR (NOT ST.up AND C[t-1] > ema[t-1] AND C < ema))
X_L: ST flips down; X_S: ST flips up; exits take priority
native take profit = TakeProfitPercent%; zero disables it; no separate stop loss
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
| `AtrPeriod` | `10` |
| `AtrFactor` | `3.0` |
| `EmaLength` | `20` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |
| `TakeProfitPercent` | `0` |

## Datos y ejecución

[C#](CS/SupertrendEmaReboundStrategy.cs) · [Python](PY/supertrend_ema_rebound_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
