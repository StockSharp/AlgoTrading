# 200-SMA-Buffer-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die 200-SMA-Buffer-Strategie handelt auf Basis des Abstands des Preises von einem langfristigen einfachen gleitenden Durchschnitt. Sie kauft, wenn der Schlusskurs einen bestimmten Prozentsatz über der SMA steigt, und steigt aus, wenn der Preis einen definierten Prozentsatz darunter fällt. Der Ansatz zielt darauf ab, langfristigen Momentum zu erfassen und dabei einen Puffer um den gleitenden Durchschnitt zu erlauben.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := C > SMA(SmaLength)*(1+EntryPercent/100)
S := false
X_L := C < SMA(SmaLength)*(1-ExitPercent/100)
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| SmaLength | 200 |
| EntryPercent | 5 |
| ExitPercent | 3 |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/SmaBufferStrategy.cs)
- [Python](PY/sma_buffer_strategy.py)
