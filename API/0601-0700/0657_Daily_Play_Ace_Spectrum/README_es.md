# Estrategia Daily Play Ace Spectrum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia que reproduce el estudio "Day Play Ace Spectrum" de TradingView dibujando líneas entre precios de apertura pasados. No contiene reglas de trading y está destinada únicamente a la visualización.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Solo velas nuevas terminadas actualizan resultados. Entradas incompletas, repetidas o anteriores conservan el estado. C# y Python calculan igual; el módulo no registra órdenes de negociación.

```text
retain the latest LookbackPeriod finished candle open times and opening prices
each new finished candle connects every retained previous open to its current open
left endpoint = (previous OpenTime, previous OpenPrice)
right endpoint = (current OpenTime, current OpenPrice)
LineCount, GetStartTime/Price and EndTime/Price expose the current bounded geometry
an attached StockSharp chart receives the line endpoints; no chart is required for calculation
active, duplicate and older candles leave geometry unchanged; no orders
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Days` |
| `LookbackPeriod` | `20` |

