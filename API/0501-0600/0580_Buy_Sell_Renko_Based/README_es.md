# Buy Sell Renko Based
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Construye ladrillos Renko con cierres base terminados. El tamaño del intervalo actual es el **ATR de Wilder formado anterior**, sin usar el rango futuro de la vela actual. El primer cierre válido establece el ancla; no opera hasta recorrer un ladrillo completo.

Continuar exige un ladrillo desde el último cierre Renko. Invertir una dirección establecida exige dos; los ladrillos posteriores continúan desde la inversión. Un movimiento grande puede completar varios ladrillos, calculados en tiempo constante. El tamaño cambia entre intervalos base y las distancias incompletas no cambian dirección.

Los ladrillos alcistas completos fijan `+Volume`, los bajistas `−Volume`. La dirección opuesta negocia toda la diferencia respecto a la posición realmente ejecutada. El color de la vela original no basta para entrar ni invertir. No hay objetivos de beneficio ni stops protectores; la señal Renko opuesta cierra y revierte la exposición.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `AtrLength` | `10` |
| `CandleType` | `00:01:00` |
