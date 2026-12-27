# Williams R Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
w = Williams %R(WilliamsRPeriod); m = C[t]-C[t-MomentumPeriod]
mu = SMA(m,MomentumPeriod)

L_entry: w < WilliamsROversold AND m > mu
S_entry: w > WilliamsROverbought AND m <= mu
X_L: w > -50
X_S: w < -50
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 1 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `WilliamsRPeriod` | `14` |
| `MomentumPeriod` | `14` |
| `WilliamsROversold` | `-80m` |
| `WilliamsROverbought` | `-20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/WilliamsPercentRWithMomentumStrategy.cs) | [Python](PY/williams_percent_r_with_momentum_strategy.py)
