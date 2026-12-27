# Correlación de Volatilidad Crypto con Bitcoin
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia entra en posición larga cuando la volatilidad de Bitcoin sube junto con el índice BVOL7D y el precio cotiza por encima de su EMA. Sale cuando el precio cae de nuevo por debajo de la EMA.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Las observaciones externas deben suministrarse explícitamente. Las pruebas de mecánica con BTC/TON no validan su significado económico ni rentabilidad. Los datos ausentes o futuros no se sustituyen por el precio negociado.

```text
VolatilitySecurity must explicitly supply BVOL7D (or the declared external volatility series)
both securities must have finished candles at exactly the same UTC timestamp
VIXFix = 100*(highest(market.Close,VixFixLength)-market.Low)/highest(market.Close,VixFixLength)
E = EMA(market.Close,EmaLength), seeded by SMA
flat and VIXFix > previousVIXFix and external.Close > previousExternalClose and market.Close > E => target +Volume
held long and market.Close < E => target 0
no short entry; no implicit price substitute for the external index
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `VixFixLength` | `22` |
| `EmaLength` | `50` |
| `VolatilitySecurity` | `null` |
