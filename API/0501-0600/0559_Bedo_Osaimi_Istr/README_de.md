# Bedo Osaimi Istr-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Eine einfache Trendfolge-Strategie, die gleitende Durchschnitte der Schluss- und Eröffnungspreise vergleicht. Eine Long-Position wird eröffnet, wenn der gleitende Durchschnitt des Schlusskurses den gleitenden Durchschnitt des Eröffnungskurses nach oben kreuzt. Die Position wird umgekehrt, wenn der entgegengesetzte Kreuzung eintritt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := cross_up(SMA(C,MaLength),SMA(O,MaLength))
S := cross_down(SMA(C,MaLength),SMA(O,MaLength))
opposite_signal => reverse_full_position
forced_initial_order := false; hidden_percentage_protection := false
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| MaLength | 20 |

## Quellcode

- [C#](CS/BedoOsaimiIstrStrategy.cs)
- [Python](PY/bedo_osaimi_istr_strategy.py)
