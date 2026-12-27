# EMA Scoring — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Tres ordenaciones EMA y tres pendientes suman −6…+6; cruces de +4/−4 abren o revierten el objetivo completo.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
E1=EMA(C,EmaLength1); E2=EMA(C,EmaLength2); E3=EMA(C,EmaLength3)
score = sign(E1-E2)+sign(E1-E3)+sign(E2-E3)
      +sign(E1-priorE1)+sign(E2-priorE2)+sign(E3-priorE3)
long = crosses score upward through ScoreThreshold
short = crosses score downward through -ScoreThreshold
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength1` | `21` |
| `EmaLength2` | `50` |
| `EmaLength3` | `100` |
| `ScoreThreshold` | `4` |
