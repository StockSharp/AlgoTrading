# Optimale Dollar-Cost-Averaging-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie baut eine Position auf, indem sie einen festen Kapitalbetrag in regelmäßigen Abständen zwischen benutzerdefinierten Start- und Enddaten investiert. Jeder Kauf erfolgt zum Schlusskurs des gewählten Zeitrahmens unabhängig vom Preis und implementiert einen klassischen Dollar-Cost-Averaging-Ansatz.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
period := Daily | ISO_Monday_Weekly | Calendar_Monthly
StartDate<=UTC_date<=EndDate && not_bought(period) => buy floor_step(AmountPerPeriod/C)
hold_accumulated_position := true
automatic_sell := false
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

Der Standardzeitraum ist historisch. StartDate und EndDate für andere Zeiträume setzen; Käufe folgen dem Kalender und werden gehalten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| AmountPerPeriod | 100 |
| Interval | "Weekly" |
| StartDate | new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc) |
| EndDate | new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc) |

## Quellcode

- [C#](CS/BestDollarCostAverageStrategy.cs)
- [Python](PY/best_dollar_cost_average_strategy.py)
