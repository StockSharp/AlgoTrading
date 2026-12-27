# Buy Only EMA BB Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo compra. El centro es `EMA(close, EmaLength)` y la distancia `BandDeviation × desviación estándar poblacional(close, EmaLength)`, incluida la vela actual. Desde cero y sin bloqueo, cierre estrictamente sobre EMA y desviación no nula compra `Volume`. La banda inferior de señal fija el stop inicial. El objetivo es entrada media real más `RewardRiskRatio × max(0, entrada real − stop inicial)`.

Cada vela posterior terminada prueba primero low contra el stop anterior y luego high contra el objetivo fijo; stop gana un toque simultáneo. Cierre sobre banda superior activa seguimiento por EMA tras estas comprobaciones; el stop solo sube. Salir por beneficio bloquea entradas hasta un cierre posterior estrictamente bajo EMA; salir por stop no bloquea. Las salidas son de toda la posición a mercado tras la vela, no protección intravela.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
