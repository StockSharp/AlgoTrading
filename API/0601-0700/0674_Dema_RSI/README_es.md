# Estrategia DEMA RSI
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia opera los cruces entre el RSI de una media móvil exponencial doble y su valor suavizado. Se abre una posición larga cuando el RSI cruza al alza la línea suavizada y una posición corta en el cruce opuesto. Las posiciones pueden protegerse con take profit, stop trailing y un filtro de sesión de trading opcional.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

La protección nativa se evalúa en actualizaciones de precio desde ejecuciones reales. Los filtros de entrada no bloquean salidas protectoras. Cero desactiva una protección opcional.

```text
EMA1 = EMA(Close,MaLength); only formed EMA1 values enter EMA2 = EMA(EMA1,MaLength)
DEMA = 2*EMA1-EMA2; only formed EMA2 values enter WilderRSI(DEMA,RsiLength)
only formed, nonempty RSI values enter S = SMA(RSI,RsiSmoothingLength)
previousRSI <= previousS and RSI > S and Position <= 0 => target +Volume
previousRSI >= previousS and RSI < S and Position >= 0 => target -Volume
UseSession=true gates entries by current UTC decision time in [SessionStart,SessionEnd)
overnight sessions wrap midnight; equal start/end means unrestricted
TakeProfitPoints/TrailStopPoints are minimum-price ticks; zero disables that protection leg
enabled native market protection uses actual fills and can exit outside the entry session
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `RsiLength` | `14` |
| `RsiSmoothingLength` | `5` |
| `TakeProfitPoints` | `0` |
| `TrailStopPoints` | `0` |
| `UseSession` | `false` |
| `SessionStart` | `TimeSpan.FromHours(9)` |
| `SessionEnd` | `TimeSpan.FromHours(17)` |
