# Buying Selling Volume Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Los volúmenes comprador y vendedor se estiman con OHLC: `buy = volume × (close − low) / (high − low)`, `sell = volume − buy`; rango cero reparte por igual. La presión es `abs(buy − sell)`. Su umbral es la SMA de `Length` más `StdDev` desviaciones poblacionales, incluyendo la vela actual. VWAP semanal pondera `(high + low + close) / 3` por volumen y reinicia los lunes a las 00:00 UTC. Presión sobre el umbral, dominio comprador y cierre sobre VWAP fijan `+Volume`; dominio vendedor y cierre bajo VWAP fijan `−Volume`, con reversión completa.

Se congela ATR de Wilder al entrar y los niveles parten del precio medio realmente ejecutado. `ProfitTargetLong`, `StopLossLong`, `ProfitTargetShort` y `StopLossShort` son porcentajes del ATR: 100 equivale a un ATR, no al 100% del precio. Velas posteriores terminadas prueban high/low; el stop tiene prioridad si se tocan ambos. Una orden de mercado cierra todo después de la vela. Son estimaciones OHLC y salidas por vela, no datos del agresor ni protección intravela.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
