# Bollinger K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
B = Bollinger(C,BollingerLength,BollingerDeviation)
f = [C, RSI(14)/100, V]; z = Lloyd3(f,KMeansHistoryLength)
buffer = max(0.1*ATR(14),PriceStep)

L_entry: C < B.lower-buffer AND z = -1
S_entry: C > B.upper+buffer AND z = +1
X_L: C > B.middle
X_S: C < B.middle
```

Lloyd3 ejecuta K-means real de tres grupos sobre toda la ventana móvil. Cada característica se normaliza min-max; las constantes valen 0.5. Las semillas son la primera, mediana y última fila ordenadas por feature0+feature1 y después feature2. Asigna por distancia euclídea al cuadrado y recalcula medias hasta converger o alcanzar 32 iteraciones; los grupos vacíos conservan su centro. El grupo de la última fila se clasifica con el mismo orden de centros: bajo=-1, medio=0, alto=+1.

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 2 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `KMeansHistoryLength` | `50` |

## Código fuente

[C#](CS/BollingerKMeansStrategy.cs) | [Python](PY/bollinger_kmeans_strategy.py)
