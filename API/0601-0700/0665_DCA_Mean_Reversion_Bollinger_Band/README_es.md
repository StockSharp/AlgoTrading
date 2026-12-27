# Estrategia DCA de Reversión a la Media con Bollinger Band
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Compra una cantidad fija en dólares cuando el precio cruza por debajo de la banda inferior de Bollinger o el primer día de cada mes. Todas las posiciones se cierran en una fecha especificada.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

El presupuesto supone cotización en su misma moneda. La cantidad se redondea hacia abajo al paso y se comprueban los límites. La ejecución puede cambiar el importe real. Un archivo corto o un umbral inalcanzable no demuestra las salidas predeterminadas.

```text
M = SMA(Close,BollingerPeriod); L = M-BollingerMultiplier*populationSD(Close)
dates: OpenDate.Date <= candle.OpenTime.Date < CloseDate.Date
Bollinger signal: previousClose >= previousL and Close < L
monthly signal: first eligible formed finished candle in each new UTC calendar month
StrategyMode=Bollinger/Monthly/Combined selects the signals; simultaneous signals make one order
each signal buys floor(min(InvestmentAmount/Close,MaxVolume)/VolumeStep)*VolumeStep
quantities below MinVolume are skipped; all purchases add to the actual long
at/after CloseDate, sell the full remaining long once
decimal arithmetic preserves exact volume-step multiples in both languages
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 Minutes` |
| `InvestmentAmount` | `200` |
| `OpenDate` | `DateTime.MinValue` |
| `CloseDate` | `DateTime.MaxValue` |
| `StrategyMode` | `"Combined"` |
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
