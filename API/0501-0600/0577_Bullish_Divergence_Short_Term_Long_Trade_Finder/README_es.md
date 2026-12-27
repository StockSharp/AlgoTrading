# Bullish Divergence Short-Term Long Trade Finder
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia de divergencia precio/RSI exclusivamente larga. Calcula RSI de Wilder con cierres base terminados y horas UTC completas. El intervalo base debe dividir una hora. Una hora con velas ausentes no actualiza el filtro; una hora incompleta no aporta RSI.

Un mínimo estricto requiere `PivotLeft` vecinos anteriores y se confirma tras `PivotRight` velas posteriores. La divergencia alcista exige mínimo de precio inferior, RSI del pivote superior, separación en `[MinPivotBars, MaxPivotBars]`, RSI del pivote bajo `RsiBullConditionMin`, RSI horario bajo `RsiHourEntryThreshold` y cierre de confirmación bajo el mínimo anterior. Solo compra `Volume` sin posición.

Cierra todo el largo real cuando el RSI base supera `SellWhenRsi` o aparece un máximo confirmado de precio superior con RSI inferior dentro del mismo rango de separación. `StartProtection` añade salida de mercado al caer `StopLossPercent` desde la entrada ejecutada; cero desactiva el stop. Los pivotes utilizan información disponible al confirmar y no retroceden la operación al extremo.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
