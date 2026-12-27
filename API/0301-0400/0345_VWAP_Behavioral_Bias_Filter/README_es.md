# VWAP Behavioral Bias Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
p=cumulative VWAP((H+L+C)/3,V); r=100*(C/O-1) over BiasWindowSize
m=sum(last 5 r); v=SD(r); n=max same-sign run length minus 1
b=abs(C-O)/(H-L), or 0 if H=L
score=clamp(clamp(m/2,-.5,.5)+sign(m)*min(.3,v/10)
 +sign(m)*min(.2,n/10)+(1 if C>O else -1)*b*.2,-1,1)

L_entry: C < p AND score < -BiasThreshold
S_entry: C > p AND score > BiasThreshold
X_L: C > p
X_S: C < p
```

La puntuación bias es una heurística explícita de precios y velas; no es sentimiento observado de inversores, noticias ni una medida psicológica.

VWAP acumula precio típico × volumen desde el arranque, sin reinicio diario. Con volumen acumulado cero no se forma un valor.

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = StopLoss %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `BiasThreshold` | `0.5m` |
| `BiasWindowSize` | `20` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/VwapWithBehavioralBiasFilterStrategy.cs) | [Python](PY/vwap_with_behavioral_bias_filter_strategy.py)
