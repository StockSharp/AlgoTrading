# Bollinger Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
B=Bollinger(C,BollingerLength,BollingerDeviation)
x=scalar Kalman(C,KalmanQ,KalmanR), warmup=10

L_entry: L <= B.lower AND x > x[t-1]
S_entry: H >= B.upper AND x < x[t-1]
X_L: C >= B.middle
X_S: C <= B.middle
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, SignalCooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`SignalCooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 1 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `KalmanQ` | `0.01m` |
| `KalmanR` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `3` |

## Código fuente

[C#](CS/BollingerKalmanFilterStrategy.cs) | [Python](PY/bollinger_kalman_filter_strategy.py)
