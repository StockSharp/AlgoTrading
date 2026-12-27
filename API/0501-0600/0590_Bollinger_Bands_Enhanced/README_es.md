# Bollinger Bands Enhanced Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo compra un retroceso si toda la vela de señal permanece sobre `EMA(EmaPeriod)`: low estrictamente sobre EMA e igual o bajo banda Bollinger inferior. Bandas: `SMA(close, BollingerPeriod) ± BollingerMultiplier × desviación estándar poblacional`, incluida la vela actual.

ATR de Wilder de `AtrPeriod` queda fijo al señalar entrada. Desde el precio medio realmente ejecutado, stop está `StopAtr × ATR` debajo y activación `TrailAtr × ATR` encima. Low de una vela posterior terminada que toca stop cierra todo. Tras alcanzar high la activación, las velas siguientes también salen con cierre estrictamente bajo SMA central actual. La activación empieza en la siguiente vela, sin efecto retroactivo; stop tiene prioridad. Ambas salidas son a mercado tras completar la vela; activación no es orden de beneficio ni stop móvil ATR.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

