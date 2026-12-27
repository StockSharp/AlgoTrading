# Altcoin-Index-Korrelations-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie vergleicht EMA-Trends des gehandelten Instruments und eines Referenzindex. Sie eröffnet Long-Positionen, wenn beide schnellen EMAs über ihren langsamen EMAs liegen, und Short-Positionen, wenn beide darunter liegen. Optionale inverse Logik ermöglicht das Handeln gegen den Indextrend oder das vollständige Überspringen des Index.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
main := sign(main_fast_EMA-main_slow_EMA)
index := sign(index_fast_EMA-index_slow_EMA)*(IsInverseSignal ? -1 : 1)
IsIndexReferenceSkipped => index=main
L/S := main=index && main!=0
required := formed_inputs && (skip || main.OpenTime=index.OpenTime)
opposite_synchronized_signal => reverse_full_position
missing_or_stale_reference => no_signal
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

IndexSecurity angeben oder IsIndexReferenceSkipped ausdrücklich aktivieren. Beide ausgebildeten Kerzen müssen dieselbe Eröffnungszeit haben.

## Standardparameter

| Parameter | Standard |
|---|---|
| FastEmaLength | 47 |
| SlowEmaLength | 50 |
| IndexFastEmaLength | 47 |
| IndexSlowEmaLength | 50 |
| CandleType | 5 min |
| IsIndexReferenceSkipped | false |
| IsInverseSignal | false |
| IndexSecurity | null |

## Quellcode

- [C#](CS/AltcoinIndexCorrelationStrategy.cs)
- [Python](PY/altcoin_index_correlation_strategy.py)
