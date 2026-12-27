# Estrategia DCA 2
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia compra cuando una vela Heikin Ashi verde sigue a una roja dentro del rango de años especificado. Las posiciones se cierran parcialmente cuando el RSI cruza por debajo de un umbral o se alcanza la fecha final.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

```text
HAclose = (Open+High+Low+Close)/4
first HAopen = (Open+Close)/2; next HAopen = (previousHAopen+previousHAclose)/2
after WilderRSI(Close,RsiLength) forms, red HA -> green HA adds Volume
StartYear <= current UTC decision year <= EndYear gates entries
held long and previousRSI >= ExitRsi and RSI < ExitRsi => reduce by ExitPercent
reduction = floor(actualPosition*ExitPercent/100/VolumeStep)*VolumeStep
at first decision year > EndYear reduce once by ExitPercent, then stop all activity
ExitPercent < 100 can intentionally leave a residual long after the end year
skip reductions below minimum volume; never short
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `StartYear` | `2021` |
| `EndYear` | `9999` |
| `ExitPercent` | `50` |
| `ExitRsi` | `70` |
| `RsiLength` | `14` |
