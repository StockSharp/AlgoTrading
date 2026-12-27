# Estrategia D-BoT Alpha Short SMA y RSI
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia corta que vende cuando el RSI cruza por encima de un umbral mientras el precio permanece por debajo de una media móvil simple. Un trailing stop sigue los nuevos mínimos y las posiciones se cierran si el RSI alcanza los niveles de stop o take-profit.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

RSI usa suavizado Wilder. Las salidas móviles manuales comprueban cierres terminados y envían una orden de mercado tras finalizar la vela. El momento y precio difieren de un stop intravela.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close < S => target -Volume
lowClose = min(actualEntryFill, subsequent finished closes)
held short: R >= StopRsi OR R <= TakeProfitRsi OR Close >= lowClose*(1+TrailPercent/100) => target 0
the trailing level follows finished closes; this is a market exit after bar completion
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `80` |
| `TakeProfitRsi` | `30` |
| `TrailPercent` | `1` |
