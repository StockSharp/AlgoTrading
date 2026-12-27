# Adaptive RSI Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
w=clamp(ATR(AtrPeriod)/max(0.02*C,1),0,1)
r=RSI(MaxRsiPeriod)+(RSI(MinRsiPeriod)-RSI(MaxRsiPeriod))*w
active=V >= 0.9*SMA(V,VolumeLookback)

L_entry: active AND r <= 45-5*w
S_entry: active AND r >= 55+5*w
X_L: r >= 52
X_S: r <= 48
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 1 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `MinRsiPeriod` | `10` |
| `MaxRsiPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolumeLookback` | `20` |
| `CooldownBars` | `8` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/AdaptiveRsiVolumeStrategy.cs) | [Python](PY/adaptive_rsi_volume_strategy.py)
