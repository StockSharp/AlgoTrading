# Bar-Balance-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie misst das Gleichgewicht zwischen Aufwärts- und Abwärtsbewegungen innerhalb jeder Kerze. Ein positives Gleichgewicht deutet darauf hin, dass Käufer die Bar dominieren, während ein negatives Gleichgewicht auf Verkaufsdruck hinweist.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
balance := H=L ? 0 : (C-O)/(H-L)
average := SMA(balance,BalanceLength)
L := balance>0 && average>0
S := balance<0 && average<0
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CooldownBars | 350 |
| CandleType | 1 min |
| BalanceLength | 20 |

## Quellcode

- [C#](CS/BarBalanceStrategy.cs)
- [Python](PY/bar_balance_strategy.py)
