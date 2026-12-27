# Strategie 3x Supertrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die **3x Supertrend**-Strategie verwendet drei ATR-basierte Bänder mit unterschiedlichen Perioden und Multiplikatoren.
Eine Long-Position wird eröffnet, wenn der Preis über alle drei Bänder steigt und das schnelle Band in einen
Aufwärtstrend wechselt. Der Trade wird geschlossen, wenn der Preis unter alle Bänder fällt und damit den Verlust des bullischen Momentums signalisiert.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := SuperTrend_1 changes bearish->bullish && C>ST_1 && C>ST_2 && C>ST_3
S := false
X_L := C<ST_1 && C<ST_2 && C<ST_3
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| AtrPeriod1 | 11 |
| Factor1 | 1 |
| AtrPeriod2 | 12 |
| Factor2 | 2 |
| AtrPeriod3 | 13 |
| Factor3 | 3 |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/TripleSupertrendStrategy.cs)
- [Python](PY/triple_supertrend_strategy.py)
