# Estrategia Debug Console
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Consola de diagnóstico con historial limitado y salida de mensajes de estrategia al registro.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Solo velas nuevas terminadas actualizan resultados. Entradas incompletas, repetidas o anteriores conservan el estado. C# y Python calculan igual; el módulo no registra órdenes de negociación.

```text
WriteMessage(text) writes to the strategy log and appends to retained console history
retain only the latest MaxMessages messages; dropping old history does not suppress log output
Evaluate(finished candle) writes UTC timestamp, state and OHLC once
IsIntrabarEnabled=false: active candles are ignored
IsIntrabarEnabled=true: active candle updates are logged too
duplicate or older finished candles are ignored
MessageCount/GetMessage expose retained history; reset clears it; no orders
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaxMessages` | `100` |
| `IsIntrabarEnabled` | `false` |

