# 80-20-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie erkennt Kerzen, bei denen der Kurs in den oberen oder unteren 20 % der Sitzung schließt. Ein bullisches Signal tritt auf, wenn der Schluss im oberen Fünftel und die Eröffnung im unteren Fünftel der Spanne liegt. Ein bärisches Signal tritt auf, wenn die Eröffnung im oberen Fünftel und der Schluss im unteren Fünftel liegt. Der Ansatz zielt darauf ab, schnelle Umkehrungen von extremen Kerzenschlüssen zu erfassen.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := O<=L+(H-L)*RangePercent && C>=H-(H-L)*RangePercent
S := O>=H-(H-L)*RangePercent && C<=L+(H-L)*RangePercent
H=L => no_signal
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| RangePercent | 0.2 |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/EightyTwentyStrategy.cs)
- [Python](PY/eighty_twenty_strategy.py)
