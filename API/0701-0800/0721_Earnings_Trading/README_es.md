# Earnings Trading — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dos calendarios UTC explícitos entran una vez por ventana y salen desde la fecha indicada; MaxValue desactiva la ventana.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
entry_i = !previouslyEntered_i && EntryDate_i.Date<=OpenTime.Date<ExitDate_i.Date
exit_i = held slot i && OpenTime.Date>=ExitDate_i.Date
EntryDate_i.Date < ExitDate_i.Date; configured dates must be UTC
Direction = Long | Short; exit has priority; each configured slot enters at most once
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 d` |
| `EntryDate1` | `DateTime.MaxValue` |
| `ExitDate1` | `DateTime.MaxValue` |
| `EntryDate2` | `DateTime.MaxValue` |
| `ExitDate2` | `DateTime.MaxValue` |
| `Direction` | `Long` |
