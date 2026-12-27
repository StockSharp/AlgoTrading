# Estrategia de Seguimiento de Estadísticas Covid
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia que opera en base a la tasa de crecimiento de los casos confirmados de COVID-19.
La estrategia vende cuando el crecimiento de casos se acelera y compra cuando el crecimiento se desacelera.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Las observaciones externas deben suministrarse explícitamente. Las pruebas de mecánica con BTC/TON no validan su significado económico ni rentabilidad. Los datos ausentes o futuros no se sustituyen por el precio negociado.

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
