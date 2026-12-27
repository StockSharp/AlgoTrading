# Estrategia DCA con Cobertura
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia entra en largo después de que tres velas consecutivas cierren por encima del EMA y entra en corto después de que tres velas consecutivas cierren por debajo. Se añaden posiciones adicionales cuando el precio se mueve en contra de la última entrada en un porcentaje determinado. La posición completa se cierra una vez que el precio se mueve el porcentaje de take profit desde el precio de entrada promedio.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

```text
E = EMA(Close,EmaLength); count consecutive finished closes strictly above/below E
flat and at least 3 above => buy InitialPositionSize
flat and at least 3 below => sell InitialPositionSize
held long and Close <= latestActualEntryFill*(1-DcaIntervalPercent/100) => add InitialPositionSize
held short and Close >= latestActualEntryFill*(1+DcaIntervalPercent/100) => add a short InitialPositionSize
long Close >= weightedActualEntry*(1+TakeProfitPercent/100) => full close
short Close <= weightedActualEntry*(1-TakeProfitPercent/100) => full close
profit exit has priority over additions
this strategy uses one net position, in either direction; it does not open simultaneous independent hedged books
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `EmaLength` | `50` |
| `DcaIntervalPercent` | `2` |
| `TakeProfitPercent` | `2` |
| `InitialPositionSize` | `1` |

