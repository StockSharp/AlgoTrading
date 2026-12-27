# Estrategia Combo 2/20 EMA y CCI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Combina una señal EMA 2/20 personalizada con confirmación de tendencia por CCI. Entra largo cuando ambos indicadores son alcistas, corto cuando ambos son bajistas, y sale en caso contrario.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
fast = EMA(close, FastEmaLength)
slow = EMA(close, SlowEmaLength)
CCI = typical_price_CCI(CciLength)
target = +Volume if fast > slow && CCI > 0
    else -Volume if fast < slow && CCI < 0 else 0
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `FastEmaLength` | `2` |
| `SlowEmaLength` | `20` |
| `CciLength` | `20` |
| `CandleType` | `00:01:00` |
