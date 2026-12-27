# 30-Minuten-Kerzen-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dieser Ansatz vergleicht den Eröffnungspreis der aktuellen 30-Minuten-Kerze mit dem Schlusskurs der vorherigen Kerze.
Wenn eine neue Kerze über dem vorherigen Schlusskurs eröffnet, wird eine Long-Position eröffnet.
Wenn bereits eine Long-Position gehalten wird und die nächste Kerze unter dem vorherigen Schlusskurs eröffnet, kehrt die Strategie zu einer Short-Position um.
Alle offenen Positionen werden eine Minute vor dem Ende der aktuellen Kerze geschlossen.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

Die veröffentlichte Short-Regel setzt eine Long-Position voraus. Nach rechtzeitiger Glattstellung vor Kerzenende eröffnet eine Abwärtslücke aus einer flachen Position keinen neuen Short.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## Quellcode

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
