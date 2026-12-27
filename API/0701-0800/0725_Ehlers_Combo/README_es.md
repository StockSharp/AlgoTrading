# Ehlers Combo — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Elegant combina derivada/RMS, Fisher inversa y SuperSmoother con decycler, tendencia instantánea y señal/ruido; trigger adverso tras retención mínima.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
d = C-C[2]; rms = sqrt(mean(d^2,RmsLength)); fish = rms==0 ? 0 : tanh(d/rms)
angle = pi*sqrt(2)/Length; a=exp(-angle); c2=2*a*cos(angle); c3=-a^2
EO = (1-c2-c3)*(fish+priorFish)/2+c2*priorEO+c3*EO[2]
decycler = C-twoPoleHighPass(C,Length)
alpha = 2/(Length+1); trigger = 2*instantaneousTrend-trend[2]
SNR = variance(decycler,RmsLength)/mean(highPass^2,RmsLength)
long = EO>0 && C>decycler && trigger>trend && SNR>=SnrThreshold; short = mirrored
exit = barsHeld>=ExitLength && adverse trigger
B=(cos(.707*2*pi/Length)+sin(.707*2*pi/Length)-1)/cos(.707*2*pi/Length)
HP=(1-B/2)^2*(C-2*C[1]+C[2])+2*(1-B)*HP[1]-(1-B)^2*HP[2]
trend=(alpha-alpha^2/4)*C+alpha^2*C[1]/2-(alpha-3*alpha^2/4)*C[2]+2*(1-alpha)*trend[1]-(1-alpha)^2*trend[2]
initial trend[0..1]=C[0..1]; initial HP/EO/fish=0; zero RMS -> fish=0
zero noise: SNR=0 if signal variance is zero, otherwise unbounded
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `Length` | `20` |
| `RmsLength` | `10` |
| `SnrThreshold` | `1` |
| `ExitLength` | `5` |

Fuentes de las fórmulas: [Elegant Oscillator](https://traders.com/Documentation/FEEDbk_docs/2022/02/TradersTips.html), [Decyclers](https://traders.com/Documentation/FEEDbk_docs/2015/09/TradersTips.html).
