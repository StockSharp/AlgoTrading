# Estrategia CCI MACD

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Combina cruces del CCI con un filtro MACD y bandas EMA/ATR para operar en la dirección de la tendencia.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
CCI = typical_price_CCI(CciLength)
MACD = EMA(close, MacdFast) - EMA(close, MacdSlow)
fast = EMA(close, EmaFastLength); slow = EMA(close, EmaSlowLength)
ATR = Wilder_ATR(AtrLength)
cross_up(CCI, 0) && MACD > 0 && close > fast && close > slow && close < fast + AtrMultiplier * ATR -> target = +Volume
cross_down(CCI, 0) && MACD < 0 && close < fast && close < slow && close > fast - AtrMultiplier * ATR -> target = -Volume
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CciLength` | `20` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `EmaFastLength` | `125` |
| `EmaSlowLength` | `750` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `2` |
| `CandleType` | `00:01:00` |
