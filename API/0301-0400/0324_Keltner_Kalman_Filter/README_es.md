# Keltner Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
p = EMA(C,EmaPeriod); a=ATR(AtrPeriod)
x = scalar Kalman(C,KalmanProcessNoise,KalmanMeasurementNoise)
slope = OLS(x[t-9..t])

L_entry: C > p+AtrMultiplier*a AND slope > 0
S_entry: C < p-AtrMultiplier*a AND slope < 0
X_L: C <= p OR slope <= 0
X_S: C >= p OR slope >= 0
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

Las nuevas entradas requieren posición nula. Con una posición abierta se prioriza la salida. Una orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente bloquea otra solicitud.

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 2 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2.0m` |
| `KalmanProcessNoise` | `0.01m` |
| `KalmanMeasurementNoise` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Código fuente

[C#](CS/KeltnerKalmanStrategy.cs) | [Python](PY/keltner_kalman_strategy.py)
