# Estrategia de Bollinger Aroon

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
middle = SMA(C, BBLength); lower/upper = middle +/- BBMultiplier * SD_population(C, BBLength)
age = bars_since_most_recent_maximum(H, AroonLength); AroonUp = 100 * (AroonLength - age) / AroonLength
L: C < lower AND AroonUp > AroonConfirmation; X_L: C >= upper OR AroonUp < AroonStop
S = disabled
```

Se evalúan velas nuevas terminadas con indicadores formados. SMA y desviación poblacional incluyen el cierre actual; EMA inicia con SMA y ATR/RSI usan Wilder. Las órdenes ajustan la posición real a +Volume, -Volume o cero. Tiempos duplicados y órdenes pendientes impiden envíos duplicados.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `CandleType` | `15 min` |
| `BBLength` | `20` |
| `BBMultiplier` | `2.0` |
| `AroonLength` | `288` |
| `AroonConfirmation` | `90` |
| `AroonStop` | `70` |

## Datos y ejecución

[C#](CS/BollingerAroonStrategy.cs) · [Python](PY/bollinger_aroon_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
