# Estrategia de Seguimiento de Tendencia en Acciones

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
MA = SMA(C, MaLength); first_formed_candle_of_UTC_week => C > MA: L; C < MA: S
best = highest_close_since_entry_signal (L), lowest_close_since_entry_signal (S)
X_L: C < MA OR C <= best - ATR(AtrLen) * AtrMultiplier
X_S: C > MA OR C >= best + ATR(AtrLen) * AtrMultiplier
```

Se evalúan velas nuevas terminadas con indicadores formados. SMA y desviación poblacional incluyen el cierre actual; EMA inicia con SMA y ATR/RSI usan Wilder. Las órdenes ajustan la posición real a +Volume, -Volume o cero. Tiempos duplicados y órdenes pendientes impiden envíos duplicados.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `AtrLen` | `14` |
| `AtrMultiplier` | `2.5` |
| `CooldownBars` | `10` |
| `CandleType` | `15 min` |
| `MaLength` | `40` |

## Datos y ejecución

[C#](CS/TrendFollowingStocksStrategy.cs) · [Python](PY/trend_following_stocks_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
