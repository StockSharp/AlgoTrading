# Fortgeschrittene Multi-Saisonalitäts-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt auf Basis vordefinierter saisonaler Zeiträume. Bis zu vier Perioden können mit individuellem Eintrittsdatum, Haltetagen und Richtung konfiguriert werden.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
Periods := [MM-dd|holdingDays|Buy/Sell], 1..4
active := UTC_date in [period.start, period.start+holdingDays)
period := first_configured_active_period
target := active ? period.side*Volume : 0
expired_period => target=0
overlap_priority := configuration_order
calendar := UTC; year_boundary=true; leap_day=true
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

Periods vor dem Start konfigurieren. Es gelten UTC-Kalendertage einschließlich Jahreswechsel und Schalttagen; bei Überschneidungen hat der zuerst konfigurierte Zeitraum Vorrang.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 d |
| Periods | [] |

## Quellcode

- [C#](CS/AdvancedMultiSeasonalityStrategy.cs)
- [Python](PY/advanced_multi_seasonality_strategy.py)
