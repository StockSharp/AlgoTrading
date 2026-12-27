# Ema Grid Martingale Cooldown — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dos cruces EMA simultáneos inician rejilla larga; niveles limitados desde última compra real, martingala opcional y cierre sobre media con pausa.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
start = flat && simultaneous up-crosses of EMA pairs && barsSinceGridClose>CooldownBars
add = levels<MaxLevels && C<=lastActualBuy-GridStepPips*pip
pip = PipSize>0 ? PipSize : PriceStep
quantity = Volume*(IsMartingaleEnabled ? MartingaleMultiplier^levels : 1), bounded by MaxVolume and VolumeStep
exit = C>=actualWeightedAverage+ExitBufferPips*pip
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength1` | `9` |
| `SlowEmaLength1` | `21` |
| `FastEmaLength2` | `20` |
| `SlowEmaLength2` | `50` |
| `GridStepPips` | `100` |
| `PipSize` | `0` |
| `IsMartingaleEnabled` | `false` |
| `MartingaleMultiplier` | `2` |
| `MaxLevels` | `5` |
| `CooldownBars` | `10` |
| `ExitBufferPips` | `20` |
