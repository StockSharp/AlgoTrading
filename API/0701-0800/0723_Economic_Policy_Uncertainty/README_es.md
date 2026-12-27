# Economic Policy Uncertainty — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SMA2 de un índice EPU explícito cruza 187 para comprar; diez observaciones aceptadas después cierra el largo real.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
policyMean = SMA(explicit EPU index,SmaLength)
long = flat && crossUp(policyMean,Threshold)
exitLong = ExitPeriods subsequent accepted joined observations
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Las series externas se suministran explícitamente como instrumentos distintos con significado y unidades indicados. Las ausencias no avanzan la señal conjunta. BTC/TON no representan historia real de VIX, EPU, dominancia o resultados.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 d` |
| `SmaLength` | `2` |
| `Threshold` | `187` |
| `ExitPeriods` | `10` |
| `PolicySecurity` | `null` |
