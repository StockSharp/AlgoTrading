# Bitcoin CME–Spot Spread
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera la pata de futuros del diferencial CME Bitcoin / Bitfinex BTCUSD. Configure `Security` como futuro y `SpotSecurity` como otro instrumento al contado con la misma moneda de cotización. Ambos flujos deben aportar velas terminadas del mismo intervalo. Solo se emparejan aperturas UTC idénticas; nunca se sustituye una pata ausente por un precio antiguo.

El diferencial es `F − S`. Las bandas de Bollinger utilizan la media y la desviación estándar poblacional de los **`Length` pares anteriores**, sin incluir el actual. Sin posición, compra `Volume` bajo la banda inferior o vende `Volume` sobre la superior. No entra hasta completar la ventana ni con desviación cero.

Los cuatro niveles acumulados están a `1, 2, 3, 4 × TakeProfitStepPercent` por ciento del precio medio ponderado de las ejecuciones de entrada. Cada uno cierra un cuarto del volumen inicial ejecutado. El remanente se redondea hacia abajo al paso de volumen, por lo que posiciones pequeñas pueden combinar niveles. `MaxHoldBars` cuenta pares desde la primera ejecución y cierra todo el remanente sin necesitar otra señal. Las salidas usan cierres terminados; la pata al contado solo se observa.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |
