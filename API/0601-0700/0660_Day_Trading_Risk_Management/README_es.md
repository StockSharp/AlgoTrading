# Estrategia de Day Trading con Gestión de Riesgo
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia entra en largo cuando la EMA rápida cruza por encima de la EMA lenta mientras el RSI está por debajo del nivel de sobrecompra. Entra en corto cuando la EMA rápida cruza por debajo de la EMA lenta mientras el RSI está por encima del nivel de sobreventa. La gestión de riesgo utiliza porcentajes fijos de take profit y stop loss.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

La protección nativa se evalúa en actualizaciones de precio desde ejecuciones reales. Los filtros de entrada no bloquean salidas protectoras. Cero desactiva una protección opcional.

```text
F = EMA(Close,FastEmaPeriod); S = EMA(Close,SlowEmaPeriod); R = WilderRSI(Close,RsiLength)
previousF <= previousS and F > S and R < RsiOverbought and Position <= 0 => target +Volume
previousF >= previousS and F < S and R > RsiOversold and Position >= 0 => target -Volume
no RSI confirmation => no entry
native TakeProfitPercent and StopLossPercent protect actual filled entries on price updates
protection is fixed percentage distance, without trailing
reversals order Volume + abs(actual opposing Position)
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `FastEmaPeriod` | `20` |
| `SlowEmaPeriod` | `50` |
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `TakeProfitPercent` | `2` |
| `StopLossPercent` | `1` |
