# Bollinger EMA Stats Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dos juegos de bandas comparten SMA y desviación poblacional de `BollingerLength` cierres, incluido el actual. Sin posición, compra bajo `mean − EntryMultiplier × sd` o vende sobre `mean + EntryMultiplier × sd`. `StopMultiplier` debe superar al multiplicador de entrada. Omite entradas cuyo cierre ya pasó la banda de stop más amplia.

Fija el stop exterior al recibir la señal. En velas posteriores terminadas, cierra todo el largo si el mínimo toca el stop o el cierre alcanza la EMA actual de `EmaPeriod`; el corto usa máximos y la desigualdad contraria de EMA. El stop no se amplía con bandas futuras. Los extremos se verifican al terminar la vela y se sale a mercado; el objetivo EMA sigue cierres terminados.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
