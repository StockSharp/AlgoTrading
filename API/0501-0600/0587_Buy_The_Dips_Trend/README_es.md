# Buy The Dips Trend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Con las EMA formadas, cruce estricto de la rápida sobre la lenta fija `+Volume`; cruce bajo fija `−Volume`. La igualdad anterior permite un cruce, pero la igualdad actual no lo dispara. Los valores predeterminados son EMA 50/200 sobre cierres de un minuto. Una señal revierte toda la posición opuesta realmente ejecutada.

Las protecciones nativas `TakeProfitPercent` y `StopLossPercent` parten de ejecuciones reales de entrada y salen a mercado; cero desactiva cada protección. Pueden ejecutarse entre velas de señal. Tras una salida protectora permanece sin posición hasta un nuevo cruce; mantener la rápida al mismo lado no provoca reentrada.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
