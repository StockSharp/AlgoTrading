# Estrategia Crypto MVRV ZScore
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica el concepto MVRV Z-Score para detectar extremos entre el valor de mercado y el valor realizado.
Las posiciones se abren cuando el z-score del diferencial cruza umbrales predefinidos y se cierran en cruces opuestos.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Las observaciones externas deben suministrarse explícitamente. Las pruebas de mecánica con BTC/TON no validan su significado económico ni rentabilidad. Los datos ausentes o futuros no se sustituyen por el precio negociado.

```text
RealizedValueSecurity must explicitly identify a distinct external realized-value series
both input closes must share the same finished UTC candle timestamp; missing pairs are discarded
spread = market.Close - realizedValue.Close
window = last ZScoreCalculationPeriod synchronized spreads
z = (spread - mean(window)) / populationStandardDeviation(window)
zero deviation clears previous z and produces no signal
previousZ <= LongEntryThreshold and z > LongEntryThreshold => long signal
previousZ >= ShortEntryThreshold and z < ShortEntryThreshold => short signal
TradeDirection=null: target +Volume/-Volume; Buy/Sell permits that entry direction
an opposite forbidden-entry signal still closes an existing position
default 252 daily pairs require an external dataset with sufficient history
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Days` |
| `ZScoreCalculationPeriod` | `252` |
| `LongEntryThreshold` | `0.382` |
| `ShortEntryThreshold` | `-0.382` |
| `TradeDirection` | `null` |
| `RealizedValueSecurity` | `null` |
