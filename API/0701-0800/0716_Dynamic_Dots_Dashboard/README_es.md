# Dynamic Dots Dashboard — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La nube Ichimoku desplazada causalmente y dos EMA de retardo cero votan; la mayoría determina dirección y DashboardScore.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
mid(n) = (max(H,n)+min(L,n))/2
spanA = (mid(TenkanLength)+mid(KijunLength))/2
spanB = mid(SenkouLength); cloud uses spans from Displacement bars earlier
ZLEMA(n) = EMA(2*C-C[floor((n-1)/2)],n)
DashboardScore = cloudVote + sign(C-fastZLEMA) + sign(C-slowZLEMA)
direction = sign(DashboardScore); zero score holds position
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Con un gráfico conectado, la puntuación también se dibuja en un área separada.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `TenkanLength` | `9` |
| `KijunLength` | `26` |
| `SenkouLength` | `52` |
| `Displacement` | `26` |
| `ZeroLagFastLength` | `10` |
| `ZeroLagSlowLength` | `30` |
