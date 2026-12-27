# Averaging Down-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie eröffnet eine Position, wenn der Preis außerhalb eines ATR-basierten Bandes um den EMA bewegt. Wenn sich der Markt gegen die Position entwickelt, fügt die Strategie mit schrittweise skalierten prozentualen Abweichungen (DCA) hinzu. Gewinn wird genommen, wenn der Preis zum gemittelten Einstieg plus einem festen Prozentsatz zurückkehrt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := C > EMA(EmaLength) + ATR(AtrLength)*AtrMultiplier
S := C < EMA(EmaLength) - ATR(AtrLength)*AtrMultiplier
X_L := C >= E*(1+TpPercent/100)
X_S := C <= E*(1-TpPercent/100)
DCA_distance[k] := BaseDeviationPercent*StepScale^k/100
DCA_quantity[k] := floor_step(Volume*DcaSizeMultiplier^(k+1))
0 <= k < MaxDcaLevels; anchor := last_actual_fill
initial_quantity := Volume; cooldown_scope := new_cycles
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| EmaLength | 50 |
| AtrLength | 14 |
| AtrMultiplier | 2 |
| TpPercent | 2 |
| CooldownBars | 10 |
| BaseDeviationPercent | 1 |
| StepScale | 1.5 |
| DcaSizeMultiplier | 2 |
| MaxDcaLevels | 3 |

## Quellcode

- [C#](CS/AveragingDownStrategy.cs)
- [Python](PY/averaging_down_strategy.py)
