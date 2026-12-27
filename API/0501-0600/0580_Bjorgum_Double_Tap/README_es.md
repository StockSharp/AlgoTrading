# Bjorgum Double Tap
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera dobles suelos y techos confirmados. Un pivote estricto necesita `PivotLength` velas terminadas a cada lado. Solo sirven ternas alternas confirmadas mínimo–máximo–mínimo o máximo–mínimo–máximo; entre pivotes consecutivos del mismo tipo conserva el más extremo.

El pivote central es la línea de cuello. El borde exterior es el suelo menor o techo mayor; la altura es su distancia al cuello. La diferencia entre extremos no debe superar `PivotTolerancePercent` por ciento de esa altura. La entrada exige cruce estricto del cierre terminado después de confirmar: hacia arriba para suelo y abajo para techo. Cada patrón entra una vez desde posición nula, con objetivo `±Volume`.

Con `direction = +1` para largo y `−1` para corto, fija `stop = edge + direction × height × StopLossFib / 100` y `target = neckline + direction × height × TargetFib / 100`. Retracción cero sitúa el stop en el borde exterior. Omite entradas cuyo cierre ya haya pasado objetivo o stop. Un cierre terminado que alcanza cualquier nivel liquida todo el remanente real. Son niveles fijos por cierre, no órdenes intravela.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
