# Estrategia DCA
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia compra una cantidad fija de la moneda cotizada a intervalos regulares, ya sea en un día de la semana elegido o después de un número fijo de velas. Opcionalmente cierra todas las posiciones tras una fecha de fin especificada.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

El presupuesto supone cotización en su misma moneda. La cantidad se redondea hacia abajo al paso y se comprueban los límites. La ejecución puede cambiar el importe real. Un archivo corto o un umbral inalcanzable no demuestra las salidas predeterminadas.

```text
dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
UseDayOfWeek=false: buy after every EveryXCandles eligible online finished candles
UseDayOfWeek=true: buy at most once on each selected UTC weekday date
quantity = floor(min(CapitalToInvest/Close,MaxVolume)/VolumeStep)*VolumeStep
skip quantities below MinVolume; decimal arithmetic preserves exact step multiples
each order adds to the actual held long; no shorts or EMA signal
at/after EndDate stop buying
CloseAllOnLastCandle=true liquidates the actual remaining long once at/after EndDate
false leaves the accumulated holding; no forced test-end liquidation
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 Minutes` |
| `CapitalToInvest` | `200` |
| `StartDate` | `DateTime.MinValue` |
| `EndDate` | `DateTime.MaxValue` |
| `CloseAllOnLastCandle` | `false` |
| `UseDayOfWeek` | `false` |
| `DayOfWeek` | `DayOfWeek.Wednesday` |
| `EveryXCandles` | `72` |
