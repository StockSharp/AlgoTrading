# Dual Momentum — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Rota entre activo arriesgado y defensivo por rentabilidad absoluta/relativa; cierra toda la pierna anterior antes de comprar la nueva. Solo largos.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
riskyMomentum = riskyClose/riskyClose[Period]-1
safeMomentum = safeClose/safeClose[Period]-1
chooseRisky = riskyMomentum>0 && riskyMomentum>safeMomentum
rotation = sell entire old actual long; wait for completion; buy selected asset on next joined observation
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Las series externas se suministran explícitamente como instrumentos distintos con significado y unidades indicados. Las ausencias no avanzan la señal conjunta. BTC/TON no representan historia real de VIX, EPU, dominancia o resultados.

Se conservan los valores publicados. El mes incluido de 2024 no cubre 2025 ni calentamientos de 12×30 días o 200 semanas. Las pruebas verifican estos límites y declaran perfiles mecánicos más cortos o con fechas trasladadas.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `30 d` |
| `Period` | `12` |
| `SafeSecurity` | `null` |
