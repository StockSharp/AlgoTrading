# Estrategia de Daytrading ES por Longitud de Mecha
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia entra en una posición larga cuando la longitud total de la mecha de una vela supera su media móvil más un desplazamiento, y sale después de mantener la posición durante un número fijo de barras.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

```text
W = max(0,High-max(Open,Close)) + max(0,min(Open,Close)-Low)
window = PREVIOUS MaLength finished candles, excluding the signal candle
MaType=VolumeWeighted: average = sum(W*Volume)/sum(Volume)
MaType=Simple or all volumes zero: average = arithmetic mean(W)
flat and W > average + MaOffset*Security.PriceStep => buy Volume
close the actual remaining long after exactly HoldPeriods subsequent finished candles
no short or independent price stop
```

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `MaType` | `"VolumeWeighted"` |
| `MaOffset` | `10` |
| `HoldPeriods` | `18` |
