# Strategie mit anpassbarem MA und alternierenden Extrempunkten

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie verwendet Bollinger-Bänder, um den anpassbaren gleitenden Durchschnitt mit alternierenden Extrempunkten zu emulieren. Eine Long-Position wird eröffnet, wenn der Preis über das obere Band ausbricht, während eine Short-Position eröffnet wird, wenn der Preis unter das untere Band fällt. Der Überschreitungszustand wechselt ab und verhindert aufeinanderfolgende Trades in dieselbe Richtung.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := cross_up(H,BB.upper) && last_signal!=L
S := !L && cross_down(L,BB.lower) && last_signal!=S
last_signal := alternating_signal_state
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| Length | 50 |
| Multiplier | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/AdjustableMaAlternatingExtremitiesStrategy.cs)
- [Python](PY/adjustable_ma_alternating_extremities_strategy.py)
