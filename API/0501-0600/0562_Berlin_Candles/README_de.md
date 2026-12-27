# Berlin Candles-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategie mit benutzerdefinierten Berlin-Kerzen, die aus geglätteten Heikin-Ashi-Werten abgeleitet werden. Eine Long-Position wird eröffnet, wenn eine bullische Berlin-Kerze über der Donchian-Basislinie schließt. Eine Short-Position wird eröffnet, wenn eine bärische Berlin-Kerze unter der Basislinie schließt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
HA_C := (O+H+L+C)/4
HA_O := (previous_HA_O+previous_HA_C)/2
body := EMA(HA_C,Smoothing)-EMA(HA_O,Smoothing)
baseline := (highest(H,BaselinePeriod)+lowest(L,BaselinePeriod))/2
L := body>0 && smoothed_HA_C>baseline
S := body<0 && smoothed_HA_C<baseline
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| Smoothing | 1 |
| BaselinePeriod | 26 |
| CandleType | 5 min |

## Quellcode

- [C#](CS/BerlinCandlesStrategy.cs)
- [Python](PY/berlin_candles_strategy.py)
