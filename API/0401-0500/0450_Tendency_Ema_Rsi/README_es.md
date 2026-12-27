# Estrategia Tendency EMA + RSI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
A/B/Cema = EMA(C, EmaALength/EmaBLength/EmaCLength); rsi = RSI(C, RsiLength)
L: IsLongEnabled AND A crosses above B AND A > Cema AND B > Cema AND C > O
S: IsShortEnabled AND A crosses below B AND A < Cema AND B < Cema AND C < O
X_L: rsi > 70; X_S: rsi < 30; exits take priority
ProfitBars > 0 AND held_bars >= ProfitBars AND (C - actual_average_entry) * position_sign > 0 => X
```

Se evalúan velas nuevas terminadas con indicadores formados. SMA y desviación poblacional incluyen el cierre actual; EMA inicia con SMA y ATR/RSI usan Wilder. Las órdenes ajustan la posición real a +Volume, -Volume o cero. Tiempos duplicados y órdenes pendientes impiden envíos duplicados.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `CandleType` | `30 min` |
| `RsiLength` | `14` |
| `EmaALength` | `10` |
| `EmaBLength` | `20` |
| `EmaCLength` | `100` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |
| `ProfitBars` | `0` |

## Datos y ejecución

[C#](CS/TendencyEmaRsiStrategy.cs) · [Python](PY/tendency_ema_rsi_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
