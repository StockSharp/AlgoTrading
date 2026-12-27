# Estrategia DCA Simulation para CryptoCommunity
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia simula el promedio de costo en dólares con órdenes de seguridad opcionales y un take-profit con trailing. Comienza con una orden base y puede invertir capital adicional periódicamente o promediar hacia abajo tras caídas de precio.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

El presupuesto supone cotización en su misma moneda. La cantidad se redondea hacia abajo al paso y se comprueban los límites. La ejecución puede cambiar el importe real. Un archivo corto o un umbral inalcanzable no demuestra las salidas predeterminadas.

```text
eligible dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
flat and eligible => buy BaseAmount in quote currency
average entry uses actual fills, not signal closes
held long: safetyPeak = max(safetyPeak,Close)
if IsSafetyEnabled and Close <= safetyPeak*(1-SafetyDeviationPercent/100):
    buy SafetyAmount; reset safetyPeak to this Close
else if IsDcaEnabled and elapsed finished bars since base entry % DcaEveryCandles == 0:
    buy DcaAmount
Close >= averageFilledEntry*(1+TakeProfitPercent/100) arms profit exit
armed and trailing disabled => full market close
armed and trailing enabled => track qualifying peak; Close <= peak*(1-TrailPercent/100) closes
profit exit has priority over additions; safety has priority over a simultaneous periodic buy
at/after EndDate, liquidate the actual long and stop buying
quantity = floored quote budget / signal Close within instrument bounds
exits use finished closes, not intrabar high/low; a market fill may differ
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `BaseAmount` | `100` |
| `DcaAmount` | `10` |
| `DcaEveryCandles` | `30` |
| `IsDcaEnabled` | `true` |
| `SafetyAmount` | `100` |
| `SafetyDeviationPercent` | `15` |
| `IsSafetyEnabled` | `true` |
| `TakeProfitPercent` | `1000` |
| `TrailPercent` | `25` |
| `IsTrailingEnabled` | `true` |
| `StartDate` | `2021-11-01T00:00:00Z` |
| `EndDate` | `9999-01-01T00:00:00Z` |
