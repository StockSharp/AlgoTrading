# Estrategia Stochastic RSI SuperTrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
rsi = RSI(C, RsiLength); raw = 100 * (rsi - min(rsi, StochLength)) / (max(rsi, StochLength) - min(rsi, StochLength)); flat_range => raw = 50
K = SMA(raw, KLength); D = SMA(K, DLength); ema = EMA(C, EmaLength); ST = SuperTrend(SupertrendLength, SupertrendMultiplier)
L: IsLongEnabled AND C > ema AND ST.up AND K < 20 AND K crosses above D
S: IsShortEnabled AND C < ema AND NOT ST.up AND K > 80 AND K crosses below D
X_L: K > 80 AND K crosses below D; X_S: K < 20 AND K crosses above D; exits take priority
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
| `EmaLength` | `50` |
| `SupertrendLength` | `11` |
| `SupertrendMultiplier` | `2.0` |
| `CooldownBars` | `10` |
| `StochLength` | `14` |
| `KLength` | `3` |
| `DLength` | `3` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |

## Datos y ejecución

[C#](CS/StochRsiSupertrendStrategy.cs) · [Python](PY/stoch_rsi_supertrend_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
