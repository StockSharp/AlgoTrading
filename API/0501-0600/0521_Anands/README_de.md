# Anands-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Tagesrichtung vergleicht den gestrigen Schluss mit der Spanne des davor abgeschlossenen Tages. Ein Tagesschluss kann nicht außerhalb der eigenen Tagesspanne liegen.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
bias := yesterday.C>preceding_day.H ? +1 : yesterday.C<preceding_day.L ? -1 : 0
L := bias=+1 && latest_finished.C>preceding_intraday.H
S := bias=-1 && latest_finished.C<preceding_intraday.L
required := two_complete_UTC_days
opposite_signal => reverse_full_position_or_flat_during_cooldown
IsBreakoutStopEnabled && C beyond opposite_entry_candle_edge => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CooldownBars | 10 |
| CandleType | 15 min |
| IsBreakoutStopEnabled | false |

## Quellcode

- [C#](CS/AnandsStrategy.cs)
- [Python](PY/anands_strategy.py)
