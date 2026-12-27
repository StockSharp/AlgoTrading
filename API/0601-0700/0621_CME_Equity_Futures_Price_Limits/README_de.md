# CME Aktienindex-Futures Preislimit-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie berechnet die täglichen Preislimit-Niveaus für CME-Aktienindex-Futures. Sie erfasst einen Referenzpreis zu einer bestimmten Stunde und berechnet die Limit-up/down-Niveaus (+/-5%) sowie die -7%, -13% und -20% Limit-down-Niveaus. Die Ergebnisse werden zur Überwachung in das Log geschrieben.

## Berechnungs- und Ausführungsregeln

```text
new_UTC_date -> clear_reference
ManualReference > 0 -> reference = ManualReference
otherwise first_finished_candle_at_or_after_OffsetHour_UTC -> reference = close
freeze_reference_for_the_UTC_day
LimitUp5 = reference * 1.05; LimitDown5 = reference * 0.95
if ShowLimitDownLevels:
    LimitDown7 = reference * 0.93
    LimitDown13 = reference * 0.87
    LimitDown20 = reference * 0.80
orders = none
```

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
