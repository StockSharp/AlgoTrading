# RSI Dynamic Overbought Oversold

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
r = RSI(RsiPeriod); p = SMA(C, MovingAvgPeriod)
mu = SMA(r, MovingAvgPeriod); sigma = SD(r, MovingAvgPeriod)
low = max(mu - StdDevMultiplier*sigma, 15); high = min(mu + StdDevMultiplier*sigma, 85)

L_entry: r <= low AND C >= 0.995*p
S_entry: r >= high AND C <= 1.005*p
X_L: r >= mu OR C < 0.995*p
X_S: r <= mu OR C > 1.005*p
```

Las nuevas entradas requieren posición nula. Con una posición abierta se prioriza la salida. Una orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente bloquea otra solicitud.

Después de una orden de señal, la pausa bloquea entradas y salidas por señal durante el número configurado de muestras formadas posteriores. La protección nativa sigue activa.

`CooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = StopLossPercent %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `RsiPeriod` | `14` |
| `MovingAvgPeriod` | `50` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `48` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/RsiDynamicOverboughtOversoldStrategy.cs) | [Python](PY/rsi_dynamic_overbought_oversold_strategy.py)
