# Arpeet MACD-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Arpeet MACD-Strategie handelt MACD-Kreuzungen mit einem Nulllinien-Filter. Ein Long-Signal erscheint, wenn die MACD-Linie die Signallinie von unten kreuzt und dabei unterhalb von null bleibt. Ein Short-Signal tritt auf, wenn der MACD die Signallinie von oben kreuzt und dabei oberhalb von null liegt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
MACD := EMA(FastLength)-EMA(SlowLength)
signal := EMA(MACD,SignalLength)
L := cross_up(MACD,signal) && MACD<0
S := cross_down(MACD,signal) && MACD>0
opposite_signal => reverse_full_position_or_flat_during_cooldown
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 min |
| FastLength | 12 |
| SlowLength | 26 |
| SignalLength | 9 |
| CooldownBars | 350 |

## Quellcode

- [C#](CS/ArpeetMacdStrategy.cs)
- [Python](PY/arpeet_macd_strategy.py)
