# Bollinger Volatility Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
B = Bollinger(C, BollingerPeriod, BollingerDeviation)
a = ATR(AtrPeriod); mu = SMA(a, AtrPeriod); sigma = SD(a, AtrPeriod)
active = a >= mu + AtrDeviationMultiplier*sigma; E0 = C at entry signal
stop = E0 - side*StopLossMultiplier*a[entry signal]

L_entry: active AND a > 0 AND C >= B.upper
S_entry: active AND a > 0 AND C <= B.lower
X_L: C <= B.middle OR NOT active OR C <= stop
X_S: C >= B.middle OR NOT active OR C >= stop
```

Las nuevas entradas requieren posición nula. Con una posición abierta se prioriza la salida. Una orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente bloquea otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La distancia del stop se fija con el ATR de la señal de entrada y se mide desde el cierre E0 de esa señal mediante StopLossMultiplier. Se comprueba al cierre y sale a mercado; no hay objetivo de beneficio.

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerDeviation` | `2m` |
| `AtrPeriod` | `14` |
| `AtrDeviationMultiplier` | `2m` |
| `StopLossMultiplier` | `2m` |
| `CooldownBars` | `84` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/BollingerVolatilityBreakoutStrategy.cs) | [Python](PY/bollinger_volatility_breakout_strategy.py)
