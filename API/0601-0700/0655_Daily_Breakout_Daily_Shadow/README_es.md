# Estrategia de Ruptura Diaria con Sombra Diaria
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia opera rupturas diarias utilizando las dos últimas velas diarias completadas. Cierra cualquier posición abierta al inicio de cada nuevo día.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

```text
CandleType must be one UTC day; only completed daily candles enter the calculation
on completion of day D (start of next UTC day), first liquidate any previous position
bodyHigh/Low = max/min(Open,Close) of day D-1
day D Open < bodyHigh and day D Close > bodyHigh => open +Volume
day D Open > bodyLow and day D Close < bodyLow => open -Volume
otherwise remain flat
a new entry waits for the full exit fill; even a same-side daily signal closes then reopens
the final position awaits the next daily boundary, not an artificial test-end close
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Days` |
