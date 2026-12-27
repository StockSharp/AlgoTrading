# AO AC Handelszonen-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie reproduziert das „AO/AC Trading Zones"-Konzept. Sie kombiniert den Awesome Oscillator (AO), Acceleration/Deceleration (AC) und Bill Williams Fraktale, um eine Pyramide von Long-Positionen aufzubauen, wenn der Impuls über die Alligator-Zahnlinie beschleunigt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
AO := SMA((H+L)/2,AoFastLength)-SMA((H+L)/2,AoSlowLength)
AC := AO-SMA(AO,AcLength)
green := C>shifted_SMMA_teeth && C>EMA(EmaLength) && AO>AO[-1] && AC>AC[-1]
consecutive_green>=2 && layers<MaxPyramids => target=position+Volume
MaxPyramids<=5
confirmed_lower_fractal_high && confirmed_lower_fractal_low => target=0
fifth_consecutive_green => stop=max(previous_stop,current_low)
C<stop => target=0
fractal_confirmation := FractalLength left_bars + FractalLength right_bars
cooldown_scope := new_cycles
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| EmaLength | 50 |
| CooldownBars | 350 |
| CandleType | 1 min |
| TeethLength | 8 |
| TeethShift | 5 |
| AoFastLength | 5 |
| AoSlowLength | 34 |
| AcLength | 5 |
| FractalLength | 2 |
| MaxPyramids | 5 |

## Quellcode

- [C#](CS/AoAcTradingZonesStrategy.cs)
- [Python](PY/ao_ac_trading_zones_strategy.py)
